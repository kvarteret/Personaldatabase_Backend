using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Repositories
{
    public interface IPersonalFilRepository
    {
        Task<PersonalFil?> FindAsync(int id);
        Task<List<PersonalFil>> GetAllByPersonalAsync(int personalId);
        Task<List<PersonalFil>> GetAllAsync();
        Task<bool> AnyAsync(int personalId, string filename);
        Task AddAsync(PersonalFil entity);
        void Update(PersonalFil entity);
        void Remove(PersonalFil entity);
        Task<int> SaveChangesAsync();
        int SaveChanges();
    }
}
