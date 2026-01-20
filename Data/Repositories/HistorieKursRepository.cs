using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IHistorieKursRepository
    {
        void Add(Historie_Kurs entity);
        void Update(Historie_Kurs entity);
        Historie_Kurs? Get(int id);
        List<Historie_Kurs> GetAllForPerson(int personalId);
        List<Historie_Kurs> GetAllForKurs(int kursId);
        List<Historie_Kurs> GetHistorieForPeople(HashSet<int> ids);
        Dictionary<int, Kurs> GetKursByIds(HashSet<int> ids);
        Dictionary<int, Personal> GetPersonalByIds(HashSet<int> ids);
        bool Exists(Historie_Kurs entity);
        void Remove(Historie_Kurs entity);
        int SaveChanges();
    }

    public class HistorieKursRepository : RepositoryBase<Historie_Kurs>, IHistorieKursRepository
    {
        public HistorieKursRepository(KvarteretDbContext context, ILogger<HistorieKursRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Historie_Kurs entity) => _context.historie_kurs.Add(entity);

        public new void Update(Historie_Kurs entity) => _context.historie_kurs.Update(entity);

        public Historie_Kurs? Get(int id) => _context.historie_kurs.Find(id);

        public List<Historie_Kurs> GetAllForPerson(int personalId) =>
            _context.historie_kurs.Where(p => p.id_personal == personalId).ToList();

        public List<Historie_Kurs> GetAllForKurs(int kursId) =>
            _context.historie_kurs.Where(p => p.id_kurs == kursId).ToList();

        public List<Historie_Kurs> GetHistorieForPeople(HashSet<int> ids) =>
            _context.historie_kurs.Where(entity => ids.Contains(entity.id_personal)).ToList();

        public Dictionary<int, Kurs> GetKursByIds(HashSet<int> ids) =>
            _context.kurs
                .AsNoTracking()
                .Where(k => ids.Contains(k.id))
                .ToDictionary(k => k.id);

        public Dictionary<int, Personal> GetPersonalByIds(HashSet<int> ids) =>
            _context.personal
                .AsNoTracking()
                .Where(p => ids.Contains(p.id))
                .ToDictionary(p => p.id);

        public bool Exists(Historie_Kurs entity)
        {
            return _context.historie_kurs.Any(x =>
                x.id_personal == entity.id_personal &&
                x.id_kurs == entity.id_kurs &&
                x.gjennomfort_dato == entity.gjennomfort_dato);
        }

        public void Remove(Historie_Kurs entity) => _context.historie_kurs.Remove(entity);

        public new int SaveChanges() => _context.SaveChanges();
    }
}
