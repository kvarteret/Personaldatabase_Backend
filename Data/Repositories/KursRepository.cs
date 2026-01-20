using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IKursRepository
    {
        void Add(Kurs entity);
        void Update(Kurs entity);
        Kurs? Get(int id);
        List<Kurs> GetAll();
        void Remove(Kurs entity);
        bool NameExists(string name, int? excludeId = null);
        List<Grupper> GetAssociatedGrupper(int kursId);
        int SaveChanges();
    }

    public class KursRepository : RepositoryBase<Kurs>, IKursRepository
    {
        public KursRepository(KvarteretDbContext context, ILogger<KursRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Kurs entity) => _context.kurs.Add(entity);

        public new void Update(Kurs entity) => _context.kurs.Update(entity);

        public Kurs? Get(int id) => _context.kurs.Find(id);

        public new List<Kurs> GetAll() => _context.kurs.ToList();

        public void Remove(Kurs entity) => _context.kurs.Remove(entity);

        public bool NameExists(string name, int? excludeId = null)
        {
            return _context.kurs.AsNoTracking()
                .Any(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
        }

        public List<Grupper> GetAssociatedGrupper(int kursId)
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
