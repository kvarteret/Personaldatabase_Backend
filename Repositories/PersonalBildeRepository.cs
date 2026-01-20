using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Repositories
{
    public class PersonalBildeRepository : IPersonalBildeRepository
    {
        private readonly KvarteretDbContext _context;

        public PersonalBildeRepository(KvarteretDbContext context)
        {
            _context = context;
        }

        public Task<Personal_Bilde?> FindAsync(int personalId) => _context.personal_bilde.FindAsync(personalId).AsTask();

        public Task AddAsync(Personal_Bilde entity) => _context.personal_bilde.AddAsync(entity).AsTask();

        public void Remove(Personal_Bilde entity) => _context.personal_bilde.Remove(entity);

        public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
    }
}
