using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IPaarorendeRepository
    {
        void Add(Paarorende entity);
        void Update(Paarorende entity);
        Paarorende? Get(int id);
        List<Paarorende> GetAllForPerson(int personalId);
        void Remove(Paarorende entity);
        int SaveChanges();
    }

    public class PaarorendeRepository : RepositoryBase<Paarorende>, IPaarorendeRepository
    {
        public PaarorendeRepository(KvarteretDbContext context, ILogger<PaarorendeRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Paarorende entity) => _context.paarorende.Add(entity);

        public new void Update(Paarorende entity) => _context.paarorende.Update(entity);

        public Paarorende? Get(int id) => _context.paarorende.Find(id);

        public List<Paarorende> GetAllForPerson(int personalId) =>
            _context.paarorende.Where(entity => entity.id_personal == personalId).ToList();

        public void Remove(Paarorende entity) => _context.paarorende.Remove(entity);

        public new int SaveChanges() => _context.SaveChanges();
    }
}
