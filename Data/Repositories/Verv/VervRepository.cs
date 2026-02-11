using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Verv
{
    public interface IVervRepository
    {
        void Add(Db.Verv entity);
        void Update(Db.Verv entity);
        Task<Db.Verv?> Get(int id);
        Task<List<Db.Verv>> GetAll();
        Task<List<Db.Verv>> GetAllForGroup(int gruppeId);
        Task<List<Db.Historie>> GetHistorieForVerv(int vervId);
        void Remove(Db.Verv entity);
        Task<int> SaveChanges();
    }

    public class VervRepository : RepositoryBase<Db.Verv>, IVervRepository
    {
        public VervRepository(KvarteretDbContext context, ILogger<VervRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Verv entity) => _context.verv.Add(entity);

        public new void Update(Db.Verv entity) => _context.verv.Update(entity);

        public Task<Db.Verv?> Get(int id) =>
            _context.verv.FirstOrDefaultAsync(v => v.id == id);

        public new Task<List<Db.Verv>> GetAll() => _context.verv.ToListAsync();

        public Task<List<Db.Verv>> GetAllForGroup(int gruppeId) =>
            _context.verv.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        public Task<List<Db.Historie>> GetHistorieForVerv(int vervId) =>
            _context.historie.Where(x => x.id_verv == vervId).ToListAsync();

        public void Remove(Db.Verv entity) => _context.verv.Remove(entity);
    }
}
