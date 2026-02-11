using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Media
{
    public interface IPersonalBildeRepository
    {
        Task<Db.Personal_Bilde?> Get(int personalId);
        void Add(Db.Personal_Bilde bilde);
        void Remove(Db.Personal_Bilde bilde);
        Task<int> SaveChanges();
    }

    public class PersonalBildeRepository : RepositoryBase<Db.Personal_Bilde>, IPersonalBildeRepository
    {
        public PersonalBildeRepository(KvarteretDbContext context, ILogger<PersonalBildeRepository> logger)
            : base(context, logger)
        {
        }

        public Task<Db.Personal_Bilde?> Get(int personalId) =>
            _context.personal_bilde.FindAsync(personalId).AsTask();

        public new void Add(Db.Personal_Bilde bilde) => _context.personal_bilde.Add(bilde);

        public void Remove(Db.Personal_Bilde bilde) => _context.personal_bilde.Remove(bilde);
    }
}
