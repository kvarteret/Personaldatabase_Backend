using System.Collections.Generic;
using System.Linq;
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
        Db.Paarorende? Get(int id);
        List<Db.Paarorende> GetAllForPerson(int personalId);
        void Remove(Db.Paarorende entity);
        int SaveChanges();
    }

    public class PaarorendeRepository : RepositoryBase<Db.Paarorende>, IPaarorendeRepository
    {
        public PaarorendeRepository(KvarteretDbContext context, ILogger<PaarorendeRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Paarorende entity) => _context.paarorende.Add(entity);

        public new void Update(Db.Paarorende entity) => _context.paarorende.Update(entity);

        public Db.Paarorende? Get(int id) => _context.paarorende.Find(id);

        public List<Db.Paarorende> GetAllForPerson(int personalId) =>
            _context.paarorende.Where(entity => entity.id_personal == personalId).ToList();

        public void Remove(Db.Paarorende entity) => _context.paarorende.Remove(entity);

        public new int SaveChanges() => _context.SaveChanges();
    }
}
