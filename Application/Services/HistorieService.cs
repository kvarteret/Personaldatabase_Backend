#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Utils;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Application.Services
{
    public interface IHistorieService
    {
        Task<int> Add(Historie entity);
        Task<List<int>> AddAll(IEnumerable<Historie> entities);
        Task Update(Historie entity);
        Task<Historie?> Get(int id);
        Task<List<Historie>> GetAllForPerson(int personalId);
        Task<List<HistorieListItemForPersonal>> GetAllForPersonalView(int personalId);
        Task<List<HistorieListItemForGruppe>> GetAllForGroupView(int gruppeId);
        Task Remove(Historie entity);
    }

    public class HistorieService : IHistorieService
    {
        private readonly KvarteretDbContext _context;

        public HistorieService(KvarteretDbContext context)
        {
            _context = context;
        }

        public async Task<int> Add(Historie entity)
        {
            _context.historie.Add(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add historie");
            }

            return entity.id;
        }

        public async Task<List<int>> AddAll(IEnumerable<Historie> entities)
        {
            var ids = new List<int>();
            foreach (var entity in entities)
            {
                if (!IsValid(entity))
                {
                    continue;
                }

                _context.historie.Add(entity);
                var result = await _context.SaveChangesAsync();
                if (result != 0)
                {
                    ids.Add(entity.id);
                }
            }

            return ids;
        }

        public async Task Update(Historie entity)
        {
            _context.historie.Update(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update historie");
            }
        }

        public Task<Historie?> Get(int id) =>
            _context.historie.FirstOrDefaultAsync(h => h.id == id);

        public Task<List<Historie>> GetAllForPerson(int personalId) =>
            _context.historie
                .Where(entity => entity.id_personal == personalId)
                .OrderByDescending(x => x.semester)
                .ToListAsync();

        public async Task<List<HistorieListItemForPersonal>> GetAllForPersonalView(int personalId)
        {
            var historie = await GetAllForPerson(personalId);

            var vervIds = historie
                .Where(h => h.id_verv != null)
                .Select(h => h.id_verv)
                .ToHashSet();
            var vervIdToVervInfo = await _context.verv
                .Where(v => vervIds.Contains(v.id))
                .ToDictionaryAsync(verv => verv.id);

            var groupIds = historie.Select(h => h.id_gruppe).ToHashSet();
            var groupIdToGroupInfo = await _context.grupper
                .Where(g => groupIds.Contains(g.id))
                .ToDictionaryAsync(group => group.id);

            var output = new List<HistorieListItemForPersonal>();
            foreach (var historyEntity in historie)
            {
                var group = groupIdToGroupInfo[historyEntity.id_gruppe];
                Verv? verv = null;
                if (historyEntity.id_verv != null)
                {
                    vervIdToVervInfo.TryGetValue(historyEntity.id_verv.Value, out verv);
                }
                var pingvinPoeng = historyEntity.signert_kontrakt ? verv?.pingvinpoeng ?? 0 : 0;

                output.Add(new HistorieListItemForPersonal(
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

        public async Task<List<HistorieListItemForGruppe>> GetAllForGroupView(int gruppeId)
        {
            var personalHistorieQuery = await _context.historie
                .Where(entity => entity.id_gruppe == gruppeId)
                .Join(_context.personal,
                    x => x.id_personal,
                    x => x.id,
                    (historie, personal) => new { historie, personal })
                .ToListAsync();

            var resultList = personalHistorieQuery
                .GroupJoin(_context.personal_kort,
                    x => x.personal.id,
                    x => x.id_personal,
                    (x, kort) => new PersonalGruppeKort
                    {
                        personal = x.personal,
                        historie = x.historie,
                        kort = kort,
                    })
                .OrderByDescending(x => x.historie.semester)
                .ThenByDescending(x => x.historie.id_verv)
                .ToList();

            var vervIdsToFetch = resultList
                .Select(h => h.historie.id_verv)
                .Where(id => id.HasValue)
                .Select(id => id.Value)
                .ToHashSet();
            var vervIdToVervInformation = await _context.verv
                .Where(v => vervIdsToFetch.Contains(v.id))
                .ToDictionaryAsync(verv => verv.id);

            var output = new List<HistorieListItemForGruppe>();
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

                output.Add(new HistorieListItemForGruppe(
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

        public async Task Remove(Historie entity)
        {
            _context.historie.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove historie");
            }
        }

        private bool IsValid(Historie historie)
        {
            if (!SemesterUtils.IsValidSemester(historie.semester))
            {
                return false;
            }

            return !_context.historie.Any(x =>
                x.id_personal == historie.id_personal &&
                x.id_gruppe == historie.id_gruppe &&
                x.semester == historie.semester);
        }

        private class PersonalGruppeKort
        {
            public Personal personal { get; set; } = null!;
            public Historie historie { get; set; } = null!;
            public IEnumerable<Personal_Kort> kort { get; set; } = new List<Personal_Kort>();
        }
    }
}
