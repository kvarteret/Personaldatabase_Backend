using System.Threading.Tasks;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Repositories
{
    public interface IPersonalBildeRepository
    {
        Task<Personal_Bilde?> FindAsync(int personalId);
        Task AddAsync(Personal_Bilde entity);
        void Remove(Personal_Bilde entity);
        Task<int> SaveChangesAsync();
    }
}
