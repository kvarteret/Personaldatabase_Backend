using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IPersonalKortRepository
    {
        void Add(Personal_Kort kort);
        Task<Personal_Kort?> GetById(int kortId);
        Task<List<Personal_Kort>> GetAllForPerson(int personalId);
        void Remove(Personal_Kort kort);
        Task<int> SaveChanges();
    }

    public class PersonalKortRepository : RepositoryBase<Personal_Kort>, IPersonalKortRepository
    {
        public PersonalKortRepository(KvarteretDbContext context, ILogger<PersonalKortRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Personal_Kort kort) => _context.personal_kort.Add(kort);

        public new Task<Personal_Kort?> GetById(int kortId) => _context.personal_kort.FindAsync(kortId).AsTask();

        public Task<List<Personal_Kort>> GetAllForPerson(int personalId) =>
            _context.personal_kort.Where(k => k.id_personal == personalId).ToListAsync();

        public void Remove(Personal_Kort kort) => _context.personal_kort.Remove(kort);
    }
}
