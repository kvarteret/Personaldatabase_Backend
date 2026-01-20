#nullable enable
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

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
        private readonly KvarteretDbContext _context;

        public HistorieKursService(KvarteretDbContext context)
        {
            _context = context;
        }

        public int Add(Historie_Kurs entity)
        {
            if (Exists(entity))
            {
                throw new DuplicateException("Historie_Kurs", $"{entity.id_personal}:{entity.id_kurs}:{entity.gjennomfort_dato}");
            }

            _context.historie_kurs.Add(entity);
            var result = _context.SaveChanges();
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
                if (Exists(entity))
                {
                    continue;
                }

                _context.historie_kurs.Add(entity);
                var result = _context.SaveChanges();
                if (result != 0)
                {
                    ids.Add(entity.id);
                }
            }

            return ids;
        }

        public void Update(Historie_Kurs entity)
        {
            _context.historie_kurs.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update historie_kurs");
            }
        }

        public Historie_Kurs? Get(int id) => _context.historie_kurs.Find(id);

        public List<Historie_Kurs> GetAllForPerson(int personalId) =>
            _context.historie_kurs.Where(p => p.id_personal == personalId).ToList();

        public List<HistorieKursListItemForPersonal> GetAllForPersonalView(int personalId)
        {
            var result = _context.historie_kurs
                .Where(p => p.id_personal == personalId)
                .OrderByDescending(x => x.gjennomfort_dato)
                .ToList();

            var kursIds = result.Select(x => x.id_kurs).ToHashSet();
            var kursById = _context.kurs
                .Where(k => kursIds.Contains(k.id))
                .ToDictionary(k => k.id);

            return result.Select(x =>
            {
                var kurs = kursById[x.id_kurs];
                return new HistorieKursListItemForPersonal(x.id, kurs.id, kurs.navn, x.gjennomfort_dato);
            }).ToList();
        }

        public List<HistorieKursListItemForKurs> GetAllForKursView(int kursId)
        {
            var result = _context.historie_kurs
                .Where(p => p.id_kurs == kursId)
                .OrderByDescending(x => x.gjennomfort_dato)
                .ToList();

            var personIds = result.Select(x => x.id_personal).ToHashSet();
            var personById = _context.personal
                .Where(p => personIds.Contains(p.id))
                .ToDictionary(p => p.id);

            return result.Select(x =>
            {
                var person = personById[x.id_personal];
                return new HistorieKursListItemForKurs(x.id, person.id, person.GetFullName(), x.gjennomfort_dato);
            }).ToList();
        }

        public void Remove(Historie_Kurs entity)
        {
            _context.historie_kurs.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove historie_kurs");
            }
        }

        private bool Exists(Historie_Kurs entity)
        {
            return _context.historie_kurs.Any(x =>
                x.id_personal == entity.id_personal &&
                x.id_kurs == entity.id_kurs &&
                x.gjennomfort_dato == entity.gjennomfort_dato);
        }
    }
}
