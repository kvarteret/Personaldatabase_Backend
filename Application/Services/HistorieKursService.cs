#nullable enable
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services
{
    public interface IHistorieKursService
    {
        int Add(Historie_Kurs entity);
        List<int> AddAll(IEnumerable<Historie_Kurs> entities);
        void Update(Historie_Kurs entity);
        Historie_Kurs? Get(int id);
        List<Historie_Kurs> GetAllForPerson(int personalId);
        List<HistorieKursListItemForPersonal> GetAllForPersonalView(int personalId);
        List<HistorieKursListItemForKurs> GetAllForKursView(int kursId);
        void Remove(Historie_Kurs entity);
    }

    public class HistorieKursService : IHistorieKursService
    {
        private readonly IHistorieKursRepository _historieKursRepository;

        public HistorieKursService(IHistorieKursRepository historieKursRepository)
        {
            _historieKursRepository = historieKursRepository;
        }

        public int Add(Historie_Kurs entity)
        {
            if (_historieKursRepository.Exists(entity))
            {
                throw new DuplicateException("Historie_Kurs", $"{entity.id_personal}:{entity.id_kurs}:{entity.gjennomfort_dato}");
            }

            _historieKursRepository.Add(entity);
            var result = _historieKursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add historie_kurs");
            }

            return entity.id;
        }

        public List<int> AddAll(IEnumerable<Historie_Kurs> entities)
        {
            var ids = new List<int>();
            foreach (var entity in entities)
            {
                if (_historieKursRepository.Exists(entity))
                {
                    continue;
                }

                _historieKursRepository.Add(entity);
                var result = _historieKursRepository.SaveChanges();
                if (result != 0)
                {
                    ids.Add(entity.id);
                }
            }

            return ids;
        }

        public void Update(Historie_Kurs entity)
        {
            _historieKursRepository.Update(entity);
            var result = _historieKursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update historie_kurs");
            }
        }

        public Historie_Kurs? Get(int id) => _historieKursRepository.Get(id);

        public List<Historie_Kurs> GetAllForPerson(int personalId) =>
            _historieKursRepository.GetAllForPerson(personalId);

        public List<HistorieKursListItemForPersonal> GetAllForPersonalView(int personalId)
        {
            var result = _historieKursRepository.GetAllForPerson(personalId)
                .OrderByDescending(x => x.gjennomfort_dato)
                .ToList();

            var kursIds = result.Select(x => x.id_kurs).ToHashSet();
            var kursById = _historieKursRepository.GetKursByIds(kursIds);

            return result.Select(x =>
            {
                var kurs = kursById[x.id_kurs];
                return new HistorieKursListItemForPersonal(x.id, kurs.id, kurs.navn, x.gjennomfort_dato);
            }).ToList();
        }

        public List<HistorieKursListItemForKurs> GetAllForKursView(int kursId)
        {
            var result = _historieKursRepository.GetAllForKurs(kursId)
                .OrderByDescending(x => x.gjennomfort_dato)
                .ToList();

            var personIds = result.Select(x => x.id_personal).ToHashSet();
            var personById = _historieKursRepository.GetPersonalByIds(personIds);

            return result.Select(x =>
            {
                var person = personById[x.id_personal];
                return new HistorieKursListItemForKurs(x.id, person.id, person.GetFullName(), x.gjennomfort_dato);
            }).ToList();
        }

        public void Remove(Historie_Kurs entity)
        {
            _historieKursRepository.Remove(entity);
            var result = _historieKursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove historie_kurs");
            }
        }
    }
}
