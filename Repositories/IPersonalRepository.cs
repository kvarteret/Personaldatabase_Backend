using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Repositories
{
    public interface IPersonalRepository
    {
        Task<bool> EmailExistsAsync(string email);
        Task AddAsync(Personal entity);
        Task<Personal?> FindAsync(int id);
        Task<Personal?> FindNoTrackingAsync(int id);
        Task<List<PersonalListItemModel>> GetAllListItemsAsync();
        Task<int> SaveChangesAsync();
        void Update(Personal entity);
        void Remove(Personal entity);
        void RemoveRange<T>(IEnumerable<T> entities) where T : class;

        Task<List<Historie>> GetHistorieByPersonalAsync(int personalId);
        Task<List<Historie_Kurs>> GetHistorieKursByPersonalAsync(int personalId);
        Task<List<Personal_Kort>> GetPersonalKortByPersonalAsync(int personalId);
        Task<List<PersonalFil>> GetPersonalFilByPersonalAsync(int personalId);
        Task<List<Personal_Bilde>> GetPersonalBildeByPersonalAsync(int personalId);
        Task<List<Paarorende>> GetPaarorendeByPersonalAsync(int personalId);

        Task<int> GetPingvinSumAsync(int personalId);

        Grupper? FindGruppe(int id);
        Verv? FindVerv(int id);
        Task<Personal?> GetPersonalWithHistorieByEmailAsync(string email);

        Task<Personal_Kort?> FindPersonalKortAsync(int id);
        Task AddPersonalKortAsync(Personal_Kort entity);
        void RemovePersonalKort(Personal_Kort entity);

        Task<bool> PersonalHasHistorieInGroupAsync(int personalId, int gruppeId);
    }
}
