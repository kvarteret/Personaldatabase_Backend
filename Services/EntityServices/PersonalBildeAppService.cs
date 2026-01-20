#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Repositories;

namespace KvarteretBackend.Services
{
    public class PersonalBildeAppService : IPersonalBildeAppService
    {
        private const string ImageDirectory = "img";

        private readonly IPersonalBildeRepository _personalBildeRepository;
        private readonly IPersonalBildeService _personalBildeService;

        public PersonalBildeAppService(IPersonalBildeRepository personalBildeRepository, IPersonalBildeService personalBildeService)
        {
            _personalBildeRepository = personalBildeRepository;
            _personalBildeService = personalBildeService;
            CreateDirectory();
        }

        public async Task<ServiceResult> UploadAsync(int personalId, Microsoft.AspNetCore.Http.IFormFile? image)
        {
            var filename = "INVALID_PATH";
            var entityExists = false;

            var bilde = await _personalBildeRepository.FindAsync(personalId);
            if (bilde != null)
            {
                entityExists = true;
                filename = bilde.sha1;
                if (File.Exists(ImageDirectory + "/" + filename + "." + bilde.filetype))
                {
                    File.Delete(filename);
                }
            }

            if (!entityExists)
            {
                const string chars = "abcdef0123456789";
                var stringChars = new char[40];
                var random = new Random();
                for (var i = 0; i < stringChars.Length; i++)
                {
                    stringChars[i] = chars[random.Next(chars.Length)];
                }
                filename = new string(stringChars);
            }

            var fileExtension = await UploadHttpFormFileToAzure(filename, image);
            if (fileExtension != null)
            {
                if (!entityExists)
                {
                    await _personalBildeRepository.AddAsync(new Personal_Bilde(personalId, filename, fileExtension.Substring(1)));
                    var result = await _personalBildeRepository.SaveChangesAsync();
                    if (result == 0)
                    {
                        File.Delete(ImageDirectory + "/" + filename + fileExtension);
                        return ServiceResult.BadRequest();
                    }
                }
                else
                {
                    if (bilde == null)
                    {
                        return ServiceResult.BadRequest();
                    }
                    bilde.filetype = fileExtension.Substring(1);
                    await _personalBildeRepository.SaveChangesAsync();
                }
                return ServiceResult.Ok();
            }
            return ServiceResult.BadRequest();
        }

        public async Task<ServiceResult<Image>> GetBildeAsync(int personalId)
        {
            var sasUrl = await _personalBildeService.GetImageSasFromPersonalId(personalId);
            if (sasUrl == null) return ServiceResult<Image>.NotFound("404: No entity with this ID exist.");

            return ServiceResult<Image>.Ok(sasUrl);
        }

        public async Task<ServiceResult> RemoveAsync(int personalId)
        {
            var bilde = await _personalBildeRepository.FindAsync(personalId);

            if (bilde == null) return ServiceResult.NotFound("404: No entity with this ID exist.");

            var filePath = ImageDirectory + "/" + bilde.sha1 + "." + bilde.filetype;
            var thumbPath = ImageDirectory + "/" + bilde.sha1 + "THUMB." + bilde.filetype;
            File.Delete(filePath);
            File.Delete(thumbPath);
            _personalBildeRepository.Remove(bilde);
            var result = await _personalBildeRepository.SaveChangesAsync();
            if (result == 0) return ServiceResult.BadRequest();

            return ServiceResult.Ok();
        }

        private static void CreateDirectory()
        {
            if (!Directory.Exists(ImageDirectory))
            {
                Directory.CreateDirectory(ImageDirectory);
            }
        }

        private async Task<string?> UploadHttpFormFileToAzure(string fileName, Microsoft.AspNetCore.Http.IFormFile? image)
        {
            string? fileExtension = null;
            if (image != null && image.Length > 0)
            {
                fileExtension = Path.GetExtension(image.FileName);
                var imageName = fileName + fileExtension;

                await _personalBildeService.UploadImage(imageName, image);
            }

            return fileExtension;
        }
    }
}
