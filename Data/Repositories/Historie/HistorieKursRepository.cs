using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Historie
{
    public interface IHistorieKursRepository
    {
        void Add(Db.Historie_Kurs entity);
        void Update(Db.Historie_Kurs entity);
        Db.Historie_Kurs? Get(int id);
        List<Db.Historie_Kurs> GetAllForPerson(int personalId);
        List<Db.Historie_Kurs> GetAllForKurs(int kursId);
        List<Db.Historie_Kurs> GetHistorieForPeople(HashSet<int> ids);
        Dictionary<int, Db.Kurs> GetKursByIds(HashSet<int> ids);
        Dictionary<int, Db.Personal> GetPersonalByIds(HashSet<int> ids);
        bool Exists(Db.Historie_Kurs entity);
        void Remove(Db.Historie_Kurs entity);
        int SaveChanges();
    }

    public class HistorieKursRepository : RepositoryBase<Db.Historie_Kurs>, IHistorieKursRepository
    {
        public HistorieKursRepository(KvarteretDbContext context, ILogger<HistorieKursRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Historie_Kurs entity) => _context.historie_kurs.Add(entity);

        public new void Update(Db.Historie_Kurs entity) => _context.historie_kurs.Update(entity);

        public Db.Historie_Kurs? Get(int id) => _context.historie_kurs.Find(id);

        public List<Db.Historie_Kurs> GetAllForPerson(int personalId) =>
            _context.historie_kurs.Where(p => p.id_personal == personalId).ToList();

        public List<Db.Historie_Kurs> GetAllForKurs(int kursId) =>
            _context.historie_kurs.Where(p => p.id_kurs == kursId).ToList();

        public List<Db.Historie_Kurs> GetHistorieForPeople(HashSet<int> ids) =>
            _context.historie_kurs.Where(entity => ids.Contains(entity.id_personal)).ToList();

        public Dictionary<int, Db.Kurs> GetKursByIds(HashSet<int> ids) =>
            _context.kurs
                .AsNoTracking()
                .Where(k => ids.Contains(k.id))
                .ToDictionary(k => k.id);

        public Dictionary<int, Db.Personal> GetPersonalByIds(HashSet<int> ids) =>
            _context.personal
                .AsNoTracking()
                .Where(p => ids.Contains(p.id))
                .ToDictionary(p => p.id);

        public bool Exists(Db.Historie_Kurs entity)
        {
            return _context.historie_kurs.Any(x =>
                x.id_personal == entity.id_personal &&
                x.id_kurs == entity.id_kurs &&
                x.gjennomfort_dato == entity.gjennomfort_dato);
        }

        public void Remove(Db.Historie_Kurs entity) => _context.historie_kurs.Remove(entity);

        public new int SaveChanges() => _context.SaveChanges();
    }
}
