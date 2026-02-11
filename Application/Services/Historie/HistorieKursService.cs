#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Historie
{
    public interface IHistorieKursService
    {
        Task<int> Add(Db.Historie_Kurs entity);
        Task<List<int>> AddAll(IEnumerable<Db.Historie_Kurs> entities);
        Task Update(Db.Historie_Kurs entity);
        Task<Db.Historie_Kurs?> Get(int id);
        Task<List<Db.Historie_Kurs>> GetAllForPerson(int personalId);
        Task<List<Db.HistorieKursListItemForPersonal>> GetAllForPersonalView(int personalId);
        Task<List<Db.HistorieKursListItemForKurs>> GetAllForKursView(int kursId);
        Task Remove(Db.Historie_Kurs entity);
    }

    public class HistorieKursService : IHistorieKursService
    {
        private readonly IHistorieKursRepository _historieKursRepository;

        public HistorieKursService(IHistorieKursRepository historieKursRepository)
        {
            _historieKursRepository = historieKursRepository;
        }

        public async Task<int> Add(Db.Historie_Kurs entity)
        {
            if (await _historieKursRepository.Exists(entity))
            {
                throw new DuplicateException("Db.Historie_Kurs", $"{entity.id_personal}:{entity.id_kurs}:{entity.gjennomfort_dato}");
            }

            _historieKursRepository.Add(entity);
            var result = await _historieKursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add historie_kurs");
            }

            return entity.id;
        }

        public async Task<List<int>> AddAll(IEnumerable<Db.Historie_Kurs> entities)
        {
            var ids = new List<int>();
            foreach (var entity in entities)
            {
                if (await _historieKursRepository.Exists(entity))
                {
                    continue;
                }

                _historieKursRepository.Add(entity);
                var result = await _historieKursRepository.SaveChanges();
                if (result != 0)
                {
                    ids.Add(entity.id);
                }
            }

            return ids;
        }

        public async Task Update(Db.Historie_Kurs entity)
        {
            _historieKursRepository.Update(entity);
            var result = await _historieKursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update historie_kurs");
            }
        }

        public Task<Db.Historie_Kurs?> Get(int id) => _historieKursRepository.Get(id);

        public Task<List<Db.Historie_Kurs>> GetAllForPerson(int personalId) =>
            _historieKursRepository.GetAllForPerson(personalId);

        public async Task<List<Db.HistorieKursListItemForPersonal>> GetAllForPersonalView(int personalId)
        {
            var result = (await _historieKursRepository.GetAllForPerson(personalId))
                .OrderByDescending(x => x.gjennomfort_dato)
                .ToList();

            var kursIds = result.Select(x => x.id_kurs).ToHashSet();
            var kursById = await _historieKursRepository.GetKursByIds(kursIds);

            return result.Select(x =>
            {
                var kurs = kursById[x.id_kurs];
                return new Db.HistorieKursListItemForPersonal(x.id, kurs.id, kurs.navn, x.gjennomfort_dato);
            }).ToList();
        }

        public async Task<List<Db.HistorieKursListItemForKurs>> GetAllForKursView(int kursId)
        {
            var result = (await _historieKursRepository.GetAllForKurs(kursId))
                .OrderByDescending(x => x.gjennomfort_dato)
                .ToList();

            var personIds = result.Select(x => x.id_personal).ToHashSet();
            var personById = await _historieKursRepository.GetPersonalByIds(personIds);

            return result.Select(x =>
            {
                var person = personById[x.id_personal];
                return new Db.HistorieKursListItemForKurs(x.id, person.id, person.GetFullName(), x.gjennomfort_dato);
            }).ToList();
        }

        public async Task Remove(Db.Historie_Kurs entity)
        {
            _historieKursRepository.Remove(entity);
            var result = await _historieKursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove historie_kurs");
            }
        }
    }
}
