using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
        Task<Db.Kurs?> Get(int id);
        Task<List<Db.Kurs>> GetAll();
        void Remove(Db.Kurs entity);
        Task<bool> NameExists(string name, int? excludeId = null);
        Task<List<Db.Grupper>> GetAssociatedGrupper(int kursId);
        Task<int> SaveChanges();
    }

    public class KursRepository : RepositoryBase<Db.Kurs>, IKursRepository
    {
        public KursRepository(KvarteretDbContext context, ILogger<KursRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Kurs entity) => _context.kurs.Add(entity);

        public new void Update(Db.Kurs entity) => _context.kurs.Update(entity);

        public Task<Db.Kurs?> Get(int id) => _context.kurs.FindAsync(id).AsTask();

        public new Task<List<Db.Kurs>> GetAll() => _context.kurs.ToListAsync();

        public void Remove(Db.Kurs entity) => _context.kurs.Remove(entity);

        public Task<bool> NameExists(string name, int? excludeId = null)
        {
            return _context.kurs.AsNoTracking()
                .AnyAsync(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
        }

        public Task<List<Db.Grupper>> GetAssociatedGrupper(int kursId)
        {
            return _context.grupper_kurs_kobling
                .Where(x => x.id_kurs == kursId)
                .Join(_context.grupper,
                    kobling => kobling.id_gruppe,
                    gruppe => gruppe.id,
                    (kobling, gruppe) => gruppe)
                .ToListAsync();
        }

        public new Task<int> SaveChanges() => _context.SaveChangesAsync();
    }
}
