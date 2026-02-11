using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Personal
{
    public interface IPersonalKortRepository
    {
        void Add(Db.Personal_Kort kort);
        Task<Db.Personal_Kort?> GetById(int kortId);
        Task<List<Db.Personal_Kort>> GetAllForPerson(int personalId);
        void Remove(Db.Personal_Kort kort);
        Task<int> SaveChanges();
    }

    public class PersonalKortRepository : RepositoryBase<Db.Personal_Kort>, IPersonalKortRepository
    {
        public PersonalKortRepository(KvarteretDbContext context, ILogger<PersonalKortRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Personal_Kort kort) => _context.personal_kort.Add(kort);

        public new Task<Db.Personal_Kort?> GetById(int kortId) => _context.personal_kort.FindAsync(kortId).AsTask();

        public Task<List<Db.Personal_Kort>> GetAllForPerson(int personalId) =>
            _context.personal_kort.Where(k => k.id_personal == personalId).ToListAsync();

        public void Remove(Db.Personal_Kort kort) => _context.personal_kort.Remove(kort);
    }
}
