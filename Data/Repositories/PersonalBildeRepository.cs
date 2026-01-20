using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IPersonalBildeRepository
    {
        Task<Personal_Bilde?> Get(int personalId);
        void Add(Personal_Bilde bilde);
        void Remove(Personal_Bilde bilde);
        Task<int> SaveChanges();
    }

    public class PersonalBildeRepository : RepositoryBase<Personal_Bilde>, IPersonalBildeRepository
    {
        public PersonalBildeRepository(KvarteretDbContext context, ILogger<PersonalBildeRepository> logger)
            : base(context, logger)
        {
        }

        public Task<Personal_Bilde?> Get(int personalId) =>
            _context.personal_bilde.FindAsync(personalId).AsTask();

        public new void Add(Personal_Bilde bilde) => _context.personal_bilde.Add(bilde);

        public void Remove(Personal_Bilde bilde) => _context.personal_bilde.Remove(bilde);
    }
}
