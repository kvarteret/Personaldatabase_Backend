using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Services
{
    public interface IPersonalService
    {
        Task<ServiceResult<int>> AddAsync(PersonalAddModel model);
        Task<ServiceResult> UpdateAsync(PersonalUpdateModel model);
        Task<Personal?> GetAsync(int id);
        Task<List<PersonalListItemModel>> GetAllAsync();
        Task<ServiceResult> RemoveAsync(int id);
        Task<int> GetPingvinSumAsync(int id);
        Task<List<HistorieListItemForPersonal>> GetAllGrupperAsync(int id);
        Task<ServiceResult<int>> AddKortAsync(PersonalKortAddModel model);
        Task<Personal_Kort?> GetKortAsync(int id);
        Task<List<Personal_Kort>> GetAllKortAsync(int personalId);
        Task<ServiceResult> RemoveKortAsync(int kortId);
    }
}
