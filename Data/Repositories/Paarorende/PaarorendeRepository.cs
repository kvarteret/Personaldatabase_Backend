using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Paarorende
{
    public interface IPaarorendeRepository
    {
        void Add(Db.Paarorende entity);
        void Update(Db.Paarorende entity);
        Task<Db.Paarorende?> Get(int id);
        Task<List<Db.Paarorende>> GetAllForPerson(int personalId);
        void Remove(Db.Paarorende entity);
        Task<int> SaveChanges();
    }

    public class PaarorendeRepository : RepositoryBase<Db.Paarorende>, IPaarorendeRepository
    {
        public PaarorendeRepository(KvarteretDbContext context, ILogger<PaarorendeRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Paarorende entity) => _context.paarorende.Add(entity);

        public new void Update(Db.Paarorende entity) => _context.paarorende.Update(entity);

        public Task<Db.Paarorende?> Get(int id) => _context.paarorende.FindAsync(id).AsTask();

        public Task<List<Db.Paarorende>> GetAllForPerson(int personalId) =>
            _context.paarorende.Where(entity => entity.id_personal == personalId).ToListAsync();

        public void Remove(Db.Paarorende entity) => _context.paarorende.Remove(entity);

        public new Task<int> SaveChanges() => _context.SaveChangesAsync();
    }
}
