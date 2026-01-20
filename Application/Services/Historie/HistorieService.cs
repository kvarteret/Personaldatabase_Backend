#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Utils;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Historie
{
    public interface IHistorieService
    {
        Task<int> Add(Db.Historie entity);
        Task<List<int>> AddAll(IEnumerable<Db.Historie> entities);
        Task Update(Db.Historie entity);
        Task<Db.Historie?> Get(int id);
        Task<List<Db.Historie>> GetAllForPerson(int personalId);
        Task<List<Db.HistorieListItemForPersonal>> GetAllForPersonalView(int personalId);
        Task<List<Db.HistorieListItemForGruppe>> GetAllForGroupView(int gruppeId);
        Task Remove(Db.Historie entity);
    }

    public class HistorieService : IHistorieService
    {
        private readonly IHistorieRepository _historieRepository;

        public HistorieService(IHistorieRepository historieRepository)
        {
            _historieRepository = historieRepository;
        }

        public async Task<int> Add(Db.Historie entity)
        {
            _historieRepository.Add(entity);
            var result = await _historieRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add historie");
            }

            return entity.id;
        }

        public async Task<List<int>> AddAll(IEnumerable<Db.Historie> entities)
        {
            var ids = new List<int>();
            foreach (var entity in entities)
            {
                if (!await IsValid(entity))
                {
                    continue;
                }

                _historieRepository.Add(entity);
                var result = await _historieRepository.SaveChanges();
                if (result != 0)
                {
                    ids.Add(entity.id);
                }
            }

            return ids;
        }

        public async Task Update(Db.Historie entity)
        {
            _historieRepository.Update(entity);
            var result = await _historieRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update historie");
            }
        }

        public Task<Db.Historie?> Get(int id) => _historieRepository.Get(id);

        public Task<List<Db.Historie>> GetAllForPerson(int personalId) =>
            _historieRepository.GetAllForPerson(personalId);

        public async Task<List<Db.HistorieListItemForPersonal>> GetAllForPersonalView(int personalId)
        {
            var historie = await GetAllForPerson(personalId);

            var vervIds = historie
                .Where(h => h.id_verv.HasValue)
                .Select(h => h.id_verv!.Value)
                .ToHashSet();
            var vervIdToVervInfo = await _historieRepository.GetVervByIds(vervIds);

            var groupIds = historie.Select(h => h.id_gruppe).ToHashSet();
            var groupIdToGroupInfo = await _historieRepository.GetGrupperByIds(groupIds);

            var output = new List<Db.HistorieListItemForPersonal>();
            foreach (var historyEntity in historie)
            {
                var group = groupIdToGroupInfo[historyEntity.id_gruppe];
                Db.Verv? verv = null;
                if (historyEntity.id_verv != null)
                {
                    vervIdToVervInfo.TryGetValue(historyEntity.id_verv.Value, out verv);
                }
                var pingvinPoeng = historyEntity.signert_kontrakt ? verv?.pingvinpoeng ?? 0 : 0;

                output.Add(new Db.HistorieListItemForPersonal(
                    historyEntity.id,
                    group.id,
                    group.navn,
                    historyEntity.id_verv,
                    verv?.verv,
                    pingvinPoeng,
                    SemesterUtils.GetSemesterString(historyEntity.semester),
                    historyEntity.signert_kontrakt));
            }

            return output;
        }

        public async Task<List<Db.HistorieListItemForGruppe>> GetAllForGroupView(int gruppeId)
        {
            var historie = await _historieRepository.GetAllForGroup(gruppeId);
            if (historie.Count == 0)
            {
                return new List<Db.HistorieListItemForGruppe>();
            }

            var personalIds = historie.Select(x => x.id_personal).ToHashSet();
            var personalById = await _historieRepository.GetPersonalByIds(personalIds);
            var kortByPerson = await _historieRepository.GetPersonalKortByPersonalIds(personalIds);

            var resultList = historie
                .OrderByDescending(x => x.semester)
                .ThenByDescending(x => x.id_verv)
                .Select(h => CreatePersonalGruppeKort(h, personalById, kortByPerson))
                .Where(result => result != null)
                .Select(result => result!)
                .ToList();

            var vervIdsToFetch = resultList
                .Select(h => h.historie.id_verv)
                .Where(id => id.HasValue)
                .Select(id => id.Value)
                .ToHashSet();
            var vervIdToVervInformation = await _historieRepository.GetVervByIds(vervIdsToFetch);

            var output = new List<Db.HistorieListItemForGruppe>();
            foreach (var p in resultList)
            {
                int? vervId = null;
                string? vervName = null;
                if (p.historie.id_verv.HasValue)
                {
                    var vervIdValue = p.historie.id_verv.GetValueOrDefault();
                    vervIdToVervInformation.TryGetValue(vervIdValue, out var verv);
                    vervId = verv?.id;
                    vervName = verv?.verv;
                }

                output.Add(new Db.HistorieListItemForGruppe(
                    p.historie.id,
                    p.personal.id,
                    p.personal.GetFullName(),
                    vervId,
                    vervName,
                    p.personal.telefon,
                    p.kort.ToList(),
                    SemesterUtils.GetSemesterString(p.historie.semester),
                    p.historie.signert_kontrakt));
            }

            return output;
        }

        public async Task Remove(Db.Historie entity)
        {
            _historieRepository.Remove(entity);
            var result = await _historieRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove historie");
            }
        }

        private async Task<bool> IsValid(Db.Historie historie)
        {
            if (!SemesterUtils.IsValidSemester(historie.semester))
            {
                return false;
            }

            return !await _historieRepository.Exists(
                historie.id_personal,
                historie.id_gruppe,
                historie.semester);
        }

        private static PersonalGruppeKort? CreatePersonalGruppeKort(
            Db.Historie historie,
            Dictionary<int, Db.Personal> personalById,
            Dictionary<int, List<Db.Personal_Kort>> kortByPerson)
        {
            if (!personalById.TryGetValue(historie.id_personal, out var personal))
            {
                return null;
            }

            var kort = kortByPerson.TryGetValue(historie.id_personal, out var personKort)
                ? personKort
                : new List<Db.Personal_Kort>();

            return new PersonalGruppeKort
            {
                personal = personal,
                historie = historie,
                kort = kort
            };
        }

        private class PersonalGruppeKort
        {
            public Db.Personal personal { get; set; } = null!;
            public Db.Historie historie { get; set; } = null!;
            public IEnumerable<Db.Personal_Kort> kort { get; set; } = new List<Db.Personal_Kort>();
        }
    }
}
