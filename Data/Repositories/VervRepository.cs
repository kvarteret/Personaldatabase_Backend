using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IVervRepository
    {
        void Add(Verv entity);
        void Update(Verv entity);
        Task<Verv?> Get(int id);
        Task<List<Verv>> GetAll();
        Task<List<Verv>> GetAllForGroup(int gruppeId);
        Task<List<Historie>> GetHistorieForVerv(int vervId);
        void Remove(Verv entity);
        Task<int> SaveChanges();
    }

    public class VervRepository : RepositoryBase<Verv>, IVervRepository
    {
        public VervRepository(KvarteretDbContext context, ILogger<VervRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Verv entity) => _context.verv.Add(entity);

        public new void Update(Verv entity) => _context.verv.Update(entity);

        public Task<Verv?> Get(int id) =>
            _context.verv.FirstOrDefaultAsync(v => v.id == id);

        public new Task<List<Verv>> GetAll() => _context.verv.ToListAsync();

        public Task<List<Verv>> GetAllForGroup(int gruppeId) =>
            _context.verv.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        public Task<List<Historie>> GetHistorieForVerv(int vervId) =>
            _context.historie.Where(x => x.id_verv == vervId).ToListAsync();

        public void Remove(Verv entity) => _context.verv.Remove(entity);
    }
}
