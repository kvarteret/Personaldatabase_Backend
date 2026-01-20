#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Media;
using KvarteretBackend.Data.Repositories.Personal;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Personal
{
    /// <summary>
    /// Service for managing person files (documents) business logic.
    /// Handles local file storage and database records.
    /// </summary>
    public interface IFilManagementService
    {
        Task<int> UploadFile(int personalId, int? gruppeId, IFormFile? file);
        Task ReplaceFile(int fileId, IFormFile? file);
        Task<List<Db.PersonalFil>> GetAllFilesForPerson(int personalId);
        Task<Db.PersonalFil?> GetFileById(int id);
        Task<FileStream?> GetFileStream(Db.PersonalFil fil);
        Task<bool> PersonHasHistoryInGroup(int personalId, int gruppeId);
        Task DeleteFile(int id);
        Task<int> RemoveUnusedFiles();
    }

    public class FilManagementService : IFilManagementService
    {
        private const string FileDirectory = "files";

        private readonly IPersonalRepository _personalRepository;
        private readonly IPersonalFilRepository _personalFilRepository;
        private readonly IHistorieRepository _historieRepository;
        private readonly ILogger<FilManagementService> _logger;

        public FilManagementService(
            IPersonalRepository personalRepository,
            IPersonalFilRepository personalFilRepository,
            IHistorieRepository historieRepository,
            ILogger<FilManagementService> logger)
        {
            _personalRepository = personalRepository;
            _personalFilRepository = personalFilRepository;
            _historieRepository = historieRepository;
            _logger = logger;
            CreateBaseDirectory();
        }

        public async Task<int> UploadFile(int personalId, int? gruppeId, IFormFile? file)
        {
            // Guard clauses
            if (file == null || file.Length == 0)
            {
                throw new BusinessRuleException("No file provided");
            }

            // Check person exists
            var personExists = await _personalRepository.Exists(personalId);
            if (!personExists)
            {
                throw new NotFoundException("Db.Personal", personalId);
            }

            // Create personal file directory
            var directory = Path.Combine(FileDirectory, personalId.ToString());
            Directory.CreateDirectory(directory);

            // Check if filename already exists for this person
            var fileExists = await _personalFilRepository.FileExistsForPerson(personalId, file.FileName);

            if (fileExists)
            {
                throw new DuplicateException("Db.PersonalFil",
                    "Filnavn finnes allerede for person. Forsøk å laste opp en fil med et annet navn.");
            }

            // Save file to disk
            var filePath = Path.Combine(directory, file.FileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Create database record
            var extension = Path.GetExtension(file.FileName).TrimStart('.');
            var fil = new Db.PersonalFil(personalId, gruppeId, file.FileName, extension);

            _personalFilRepository.Add(fil);
            await _personalFilRepository.SaveChanges();

            _logger.LogInformation("Uploaded file {FileName} for personal {PersonalId}", file.FileName, personalId);

            return fil.id;
        }

        public async Task ReplaceFile(int fileId, IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                throw new BusinessRuleException("No file provided");
            }

            var fil = await _personalFilRepository.GetById(fileId);
            if (fil == null)
            {
                throw new NotFoundException("Db.PersonalFil", fileId);
            }

            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());

            // Delete old file
            var oldFilePath = Path.Combine(directory, fil.filename);
            if (File.Exists(oldFilePath))
            {
                File.Delete(oldFilePath);
            }

            // Save new file
            var newFilePath = Path.Combine(directory, file.FileName);
            using (var stream = new FileStream(newFilePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Update database record
            fil.filename = file.FileName;
            fil.filetype = Path.GetExtension(file.FileName).TrimStart('.');

            await _personalFilRepository.SaveChanges();

            _logger.LogInformation("Replaced file {FileId} with {FileName}", fileId, file.FileName);
        }

        public async Task<List<Db.PersonalFil>> GetAllFilesForPerson(int personalId)
        {
            return await _personalFilRepository.GetAllForPerson(personalId);
        }

        public async Task<Db.PersonalFil?> GetFileById(int id)
        {
            return await _personalFilRepository.GetById(id);
        }

        public async Task<bool> PersonHasHistoryInGroup(int personalId, int gruppeId)
        {
            return await _historieRepository.HasHistoryInGroup(personalId, gruppeId);
        }

        public async Task<FileStream?> GetFileStream(Db.PersonalFil fil)
        {
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            var filePath = Path.Combine(directory, fil.filename);

            if (!File.Exists(filePath))
            {
                return null;
            }

            return new FileStream(filePath, FileMode.Open, FileAccess.Read);
        }

        public async Task DeleteFile(int id)
        {
            var fil = await _personalFilRepository.GetById(id);
            if (fil == null)
            {
                throw new NotFoundException("Db.PersonalFil", id);
            }

            // Delete file from disk
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            var filePath = Path.Combine(directory, fil.filename);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            // Remove from database
            _personalFilRepository.Remove(fil);
            await _personalFilRepository.SaveChanges();

            _logger.LogInformation("Deleted file {FileId}", id);
        }

        public async Task<int> RemoveUnusedFiles()
        {
            if (!Directory.Exists(FileDirectory))
            {
                return 0;
            }

            var allFiler = await _personalFilRepository.GetAll();
            var directories = Directory.GetDirectories(FileDirectory);
            var removedCount = 0;

            foreach (var directory in directories)
            {
                var dirName = new DirectoryInfo(directory).Name;
                if (!int.TryParse(dirName, out var personId))
                {
                    continue;
                }

                foreach (var filePath in Directory.GetFiles(directory))
                {
                    var filename = Path.GetFileName(filePath);
                    var filetype = Path.GetExtension(filename).TrimStart('.');

                    if (!DbContains(allFiler, personId, filename, filetype))
                    {
                        File.Delete(filePath);
                        removedCount++;
                    }
                }
            }

            if (removedCount > 0)
            {
                _logger.LogInformation("Removed {Count} unused files from disk", removedCount);
            }

            return removedCount;
        }

        private static void CreateBaseDirectory()
        {
            if (!Directory.Exists(FileDirectory))
            {
                Directory.CreateDirectory(FileDirectory);
            }
        }

        private static bool DbContains(IEnumerable<Db.PersonalFil> files, int personId, string filename, string filetype)
        {
            foreach (var fil in files)
            {
                if (fil.id_personal == personId && fil.filename == filename && fil.filetype == filetype)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
