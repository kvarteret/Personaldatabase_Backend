using System.Threading.Tasks;

namespace KvarteretBackend.Services
{
    public interface IPersonalBildeAppService
    {
        Task<ServiceResult> UploadAsync(int personalId, Microsoft.AspNetCore.Http.IFormFile? image);
        Task<ServiceResult<Image>> GetBildeAsync(int personalId);
        Task<ServiceResult> RemoveAsync(int personalId);
    }
}
