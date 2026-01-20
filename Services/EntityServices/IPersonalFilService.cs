using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace KvarteretBackend.Services
{
    public interface IPersonalFilService
    {
        Task<ServiceResult<int>> UploadAsync(int personalId, int? gruppeId, IFormFile? file);
        Task<ServiceResult> ReplaceAsync(PersonalFil fil, IFormFile? file);
        Task<List<PersonalFil>> GetAllAvailableAsync(int personalId);
        Task<PersonalFil?> GetByIdAsync(int id);
        Task<ServiceResult<FileContentResult>> GetFileAsync(PersonalFil fil);
        Task<ServiceResult> RemoveAsync(PersonalFil fil);
        Task<ServiceResult> RemoveUnusedAsync();
        Task<bool> PersonalHasHistorieInGroupAsync(int personalId, int gruppeId);
    }
}
