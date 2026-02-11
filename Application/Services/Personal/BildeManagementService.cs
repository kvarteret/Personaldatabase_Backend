#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Media;
using KvarteretBackend.Data.Repositories.Personal;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Personal
{
    /// <summary>
    /// Service for managing person photos (bilde) business logic.
    /// Handles Azure Blob Storage integration and database records.
    /// </summary>
    public interface IBildeManagementService
    {
        Task UploadPhoto(int personalId, IFormFile? image);
        Task<Image?> GetPhoto(int personalId);
        Task RemovePhoto(int personalId);
    }

    public class BildeManagementService : IBildeManagementService
    {
        private const string ImageDirectory = "img";

        private readonly IPersonalRepository _personalRepository;
        private readonly IPersonalBildeRepository _personalBildeRepository;
        private readonly IPersonalBildeService _personalBildeService;
        private readonly ILogger<BildeManagementService> _logger;

        public BildeManagementService(
            IPersonalRepository personalRepository,
            IPersonalBildeRepository personalBildeRepository,
            IPersonalBildeService personalBildeService,
            ILogger<BildeManagementService> logger)
        {
            _personalRepository = personalRepository;
            _personalBildeRepository = personalBildeRepository;
            _personalBildeService = personalBildeService;
            _logger = logger;
            CreateDirectory();
        }

        public async Task UploadPhoto(int personalId, IFormFile? image)
        {
            if (image == null || image.Length == 0)
            {
                throw new BusinessRuleException("No image file provided");
            }

            // Check if person exists
            var personExists = await _personalRepository.Exists(personalId);
            if (!personExists)
            {
                throw new NotFoundException("Db.Personal", personalId);
            }

            // Get existing bilde or generate new filename
            var existingBilde = await _personalBildeRepository.Get(personalId);
            var filename = existingBilde?.sha1 ?? GenerateRandomFilename();

            // Delete old file if exists
            if (existingBilde != null)
            {
                var oldFilePath = $"{ImageDirectory}/{existingBilde.sha1}.{existingBilde.filetype}";
                if (File.Exists(oldFilePath))
                {
                    File.Delete(oldFilePath);
                }
            }

            // Upload to Azure
            var fileExtension = Path.GetExtension(image.FileName);
            var imageName = filename + fileExtension;
            await _personalBildeService.UploadImage(imageName, image);

            // Update or create database record
            if (existingBilde == null)
            {
                var newBilde = new Db.Personal_Bilde(personalId, filename, fileExtension.Substring(1));
                _personalBildeRepository.Add(newBilde);
            }
            else
            {
                existingBilde.filetype = fileExtension.Substring(1);
            }

            await _personalBildeRepository.SaveChanges();

            _logger.LogInformation("Uploaded photo for personal {PersonalId}", personalId);
        }

        public async Task<Image?> GetPhoto(int personalId)
        {
            var sasUrl = await _personalBildeService.GetImageSasFromPersonalId(personalId);
            return sasUrl;
        }

        public async Task RemovePhoto(int personalId)
        {
            var bilde = await _personalBildeRepository.Get(personalId);

            if (bilde == null)
            {
                throw new NotFoundException("Db.Personal_Bilde", personalId);
            }

            // Delete files
            var filePath = $"{ImageDirectory}/{bilde.sha1}.{bilde.filetype}";
            var thumbPath = $"{ImageDirectory}/{bilde.sha1}THUMB.{bilde.filetype}";

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            if (File.Exists(thumbPath))
            {
                File.Delete(thumbPath);
            }

            // Remove from database
            _personalBildeRepository.Remove(bilde);
            await _personalBildeRepository.SaveChanges();

            _logger.LogInformation("Removed photo for personal {PersonalId}", personalId);
        }

        private static string GenerateRandomFilename()
        {
            const string chars = "abcdef0123456789";
            var stringChars = new char[40];
            var random = new Random();

            for (var i = 0; i < stringChars.Length; i++)
            {
                stringChars[i] = chars[random.Next(chars.Length)];
            }

            return new string(stringChars);
        }

        private static void CreateDirectory()
        {
            if (!Directory.Exists(ImageDirectory))
            {
                Directory.CreateDirectory(ImageDirectory);
            }
        }
    }
}
