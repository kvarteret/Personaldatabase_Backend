using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Kurs
{
    public interface IKursRepository
    {
        void Add(Db.Kurs entity);
        void Update(Db.Kurs entity);
        Db.Kurs? Get(int id);
        List<Db.Kurs> GetAll();
        void Remove(Db.Kurs entity);
        bool NameExists(string name, int? excludeId = null);
        List<Db.Grupper> GetAssociatedGrupper(int kursId);
        int SaveChanges();
    }

    public class KursRepository : RepositoryBase<Db.Kurs>, IKursRepository
    {
        public KursRepository(KvarteretDbContext context, ILogger<KursRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Kurs entity) => _context.kurs.Add(entity);

        public new void Update(Db.Kurs entity) => _context.kurs.Update(entity);

        public Db.Kurs? Get(int id) => _context.kurs.Find(id);

        public new List<Db.Kurs> GetAll() => _context.kurs.ToList();

        public void Remove(Db.Kurs entity) => _context.kurs.Remove(entity);

        public bool NameExists(string name, int? excludeId = null)
        {
            return _context.kurs.AsNoTracking()
                .Any(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
        }

        public List<Db.Grupper> GetAssociatedGrupper(int kursId)
        {
            return _context.grupper_kurs_kobling
                .Where(x => x.id_kurs == kursId)
                .Join(_context.grupper,
                    kobling => kobling.id_gruppe,
                    gruppe => gruppe.id,
                    (kobling, gruppe) => gruppe)
                .ToList();
        }

        public new int SaveChanges() => _context.SaveChanges();
    }
}
