using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace KvarteretBackend.Services
{
    public class PersonalFilService : IPersonalFilService
    {
        private const string FileDirectory = "files";

        private readonly IPersonalFilRepository _personalFilRepository;
        private readonly IPersonalRepository _personalRepository;

        public PersonalFilService(IPersonalFilRepository personalFilRepository, IPersonalRepository personalRepository)
        {
            _personalFilRepository = personalFilRepository;
            _personalRepository = personalRepository;
            CreateDirectory();
        }

        public async Task<ServiceResult<int>> UploadAsync(int personalId, int? gruppeId, IFormFile? file)
        {
            if (file == null)
            {
                return ServiceResult<int>.BadRequest("Upload failed");
            }

            var directory = Path.Combine(FileDirectory, personalId.ToString());
            Directory.CreateDirectory(directory);

            var fil = new PersonalFil(personalId, gruppeId, file.FileName, Path.GetExtension(file.FileName).Substring(1));
            if (!await _personalFilRepository.AnyAsync(personalId, fil.filename))
            {
                if (await UploadFile(file, directory))
                {
                    await _personalFilRepository.AddAsync(fil);
                    var result = _personalFilRepository.SaveChanges();
                    if (result == 0)
                    {
                        File.Delete(Path.Combine(directory, file.FileName));
                        return ServiceResult<int>.BadRequest();
                    }
                    return ServiceResult<int>.Ok(fil.id);
                }
            }
            else
            {
                return ServiceResult<int>.BadRequest("Filnavn finnes allerede for person. Forsøk å laste opp en fil med et annet navn.");
            }

            return ServiceResult<int>.BadRequest("Upload failed");
        }

        public async Task<ServiceResult> ReplaceAsync(PersonalFil fil, IFormFile? file)
        {
            if (file == null)
            {
                return ServiceResult.BadRequest("Upload failed");
            }

            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            File.Delete(Path.Combine(directory, fil.filename + "." + fil.filetype));
            if (await UploadFile(file, directory))
            {
                fil.filename = file.FileName;
                fil.filetype = Path.GetExtension(file.FileName).Substring(1);
                _personalFilRepository.Update(fil);
                var result = _personalFilRepository.SaveChanges();
                if (result == 0)
                {
                    File.Delete(Path.Combine(directory, file.FileName + Path.GetExtension(file.FileName)));
                    return ServiceResult.BadRequest();
                }
                return ServiceResult.Ok();
            }
            return ServiceResult.BadRequest("Upload failed");
        }

        public Task<List<PersonalFil>> GetAllAvailableAsync(int personalId) =>
            _personalFilRepository.GetAllByPersonalAsync(personalId);

        public Task<PersonalFil?> GetByIdAsync(int id) => _personalFilRepository.FindAsync(id);

        public async Task<ServiceResult<FileContentResult>> GetFileAsync(PersonalFil fil)
        {
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            var filePath = Path.Combine(directory, fil.filename);

            if (!Path.GetExtension(filePath).Equals("." + fil.filetype))
            {
                filePath += "." + fil.filetype;
            }

            if (File.Exists(filePath))
            {
                try
                {
                    var typeOut = "image/jpeg";
                    if (fil.filetype == "png")
                    {
                        typeOut = "image/png";
                    }
                    if (fil.filetype == "pdf")
                    {
                        typeOut = "application/pdf";
                    }

                    var personal = await _personalRepository.FindAsync(fil.id_personal);
                    var personalName = personal?.GetFullName() ?? fil.filename;

                    var result = new FileContentResult(File.ReadAllBytes(filePath), typeOut)
                    {
                        FileDownloadName = personalName + " - " + fil.filename
                    };
                    return ServiceResult<FileContentResult>.Ok(result);
                }
                catch (Exception e)
                {
                    return ServiceResult<FileContentResult>.BadRequest(e.Message);
                }
            }

            return ServiceResult<FileContentResult>.Ok(null);
        }

        public async Task<ServiceResult> RemoveAsync(PersonalFil fil)
        {
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            var filePath = Path.Combine(directory, fil.filename + "." + fil.filetype);
            File.Delete(filePath);
            _personalFilRepository.Remove(fil);
            var result = _personalFilRepository.SaveChanges();
            if (result == 0) return ServiceResult.BadRequest();

            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> RemoveUnusedAsync()
        {
            if (!Directory.Exists(FileDirectory))
            {
                return ServiceResult.Ok();
            }

            var allFiles = await _personalFilRepository.GetAllAsync();
            var directories = Directory.GetDirectories(FileDirectory).ToList();
            foreach (var directory in directories)
            {
                var userId = Int32.Parse(directory.Split('\\').Last());
                var files = Directory.GetFiles(directory);
                foreach (var filepath in files)
                {
                    var filename = filepath.Split('\\').Last();
                    var filetype = filename.Split('.').Last();
                    if (!DbContains(allFiles, userId, filename, filetype))
                    {
                        File.Delete(filepath);
                    }

                }
            }

            return ServiceResult.Ok();
        }

        public Task<bool> PersonalHasHistorieInGroupAsync(int personalId, int gruppeId) =>
            _personalRepository.PersonalHasHistorieInGroupAsync(personalId, gruppeId);

        private static void CreateDirectory()
        {
            if (!Directory.Exists(FileDirectory))
            {
                Directory.CreateDirectory(FileDirectory);
            }
        }

        private static async Task<bool> UploadFile(IFormFile file, string directory)
        {
            var result = false;
            if (file != null && file.Length > 0)
            {
                var filePath = Path.Combine(directory, file.FileName);

                await using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                    result = true;
                }
            }

            return result;
        }

        private static bool DbContains(IEnumerable<PersonalFil> files, int userId, string filename, string filetype)
        {
            foreach (var fil in files)
            {
                if (fil.id_personal == userId && fil.filename == filename && fil.filetype == filetype)
                {
                    Console.Write(fil.id_personal + userId + fil.filename + filename + fil.filetype + filetype);
                    return true;
                }
            }
            return false;
        }
    }
}
