using System.Threading.Tasks;
using KvarteretBackend.Models.GenericModels;

namespace KvarteretBackend.Services
{
    public interface IPersonalKortInfoService
    {
        Task<ServiceResult<PersonalKortInfo>> GetForUserAsync(string username);
    }
}
