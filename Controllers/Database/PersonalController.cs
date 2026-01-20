#nullable enable
using KvarteretBackend.Application.DTOs.Personal;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Application.Services;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.GenericModels;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    /// <summary>
    /// Consolidated controller for all Personal-related operations:
    /// - Personal CRUD (add, update, get, remove) - USES PersonalService
    /// - Personal images (Azure Blob Storage)
    /// - Personal files (local file storage)
    /// - Personal kort (card information)
    ///
    /// THIN CONTROLLER PATTERN:
    /// - Each action is 5-10 lines
    /// - All business logic in services
    /// - Controller only handles HTTP concerns
    ///
    /// Maintains backward compatibility with existing routes by using multiple route prefixes.
    /// </summary>
    public class PersonalController : DatabaseController
    {
        // NOTE: Personal CRUD now uses PersonalService (fully refactored!)
        // NOTE: Personal Kort now uses PersonalKortService (fully refactored!)
        // TODO: Move Bilde/Fil operations to services, then remove _bildeDbSet, _filDbSet, _context
        private readonly DbSet<Personal_Bilde> _bildeDbSet;
        private readonly DbSet<PersonalFil> _filDbSet;
        private readonly IEmailSender _emailSender;
        private readonly IPersonalBildeService _personalBildeService;
        private readonly IPersonalService _personalService;
        private readonly IPersonalKortService _personalKortService;
        private readonly IHostingEnvironment _hostingEnvironment;

        private const string ImageDirectory = "img";
        private const string FileDirectory = "files";

        public PersonalController(
            IEmailSender emailSender,
            IPersonalBildeService personalBildeService,
            IPersonalService personalService,
            IPersonalKortService personalKortService,
            IHostingEnvironment environment,
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            // Personal and Kort operations use services (no more direct DB access!)
            _bildeDbSet = _context.personal_bilde;
            _filDbSet = _context.personal_fil;
            _emailSender = emailSender;
            _personalBildeService = personalBildeService;
            _personalService = personalService;
            _personalKortService = personalKortService;
            _hostingEnvironment = environment;

            CreateDirectories();
        }

        private static void CreateDirectories()
        {
            if (!Directory.Exists(ImageDirectory))
                Directory.CreateDirectory(ImageDirectory);

            if (!Directory.Exists(FileDirectory))
                Directory.CreateDirectory(FileDirectory);
        }

        #region Personal CRUD Operations

        /// <summary>
        /// Creates a new personal record
        /// THIN: 7 lines - all logic in PersonalService
        /// </summary>
        [HttpPost]
        [Route("api/personal/add")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] PersonalAddModel model)
        {
            try
            {
                var request = MapToCreateRequest(model);
                var newId = await _personalService.CreatePerson(request);
                return Ok(newId);
            }
            catch (DuplicateException ex)
            {
                return Conflict(ex.Message);
            }
        }

        /// <summary>
        /// Updates an existing personal record
        /// THIN: 8 lines - all logic in PersonalService
        /// </summary>
        [HttpPost]
        [Route("api/personal/update")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] PersonalUpdateModel model)
        {
            try
            {
                var request = MapToUpdateRequest(model);
                await _personalService.UpdatePerson(request);
                return Ok();
            }
            catch (NotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (DuplicateException ex)
            {
                return Conflict(ex.Message);
            }
        }

        /// <summary>
        /// Gets a personal record by ID
        /// THIN: 6 lines - uses service layer
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personal/get/{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var person = await _personalService.GetPersonDetails(id);
            if (person == null) return NotFound();

            // Map to old API model for backward compatibility
            return Ok(MapToLegacyPersonalModel(person));
        }

        /// <summary>
        /// Gets all personal records
        /// THIN: 4 lines - uses service layer
        /// </summary>
        [HttpGet]
        [Route("api/personal/getall")]
        [Authorize]
        public async Task<IActionResult> GetAll()
        {
            var people = await _personalService.GetAllPeople();
            return Ok(people.Select(MapToPersonalListItemModel).ToList());
        }

        /// <summary>
        /// Removes a personal record and all related data
        /// THIN: 7 lines - cascade delete handled by DB (configured in KvarteretDbContext)
        /// REMOVED: 100+ lines of manual cascade deletion code
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personal/remove/{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            try
            {
                await _personalService.DeletePerson(id);
                return Ok();
            }
            catch (NotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        #endregion

        #region Personal Data Operations

        /// <summary>
        /// Gets the total pingvinpoeng sum for a personal
        /// THIN: 4 lines - uses service layer (data already in PersonalDetails)
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personal/getpingvinsum/{id:int}")]
        [Authorize]
        public async Task<IActionResult> GetPingvinSum(int id)
        {
            var person = await _personalService.GetPersonDetails(id);
            if (person == null) return NotFound();
            return Ok(person.TotalPingvinpoeng);
        }

        /// <summary>
        /// Gets all unique groups for a personal
        /// THIN: 5 lines - uses service layer (from HistoryRecords)
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personal/getallgrupper/{id:int}")]
        [Authorize]
        public async Task<IActionResult> GetAllGrupper(int id)
        {
            var person = await _personalService.GetPersonDetails(id);
            if (person == null) return NotFound();

            // Get unique groups (most recent semester for each group)
            var uniqueGroups = person.HistoryRecords
                .GroupBy(h => h.GroupName)
                .Select(g => g.First()) // First = most recent (already ordered by semester desc in service)
                .Select(h => new HistorieListItemForPersonal(
                    h.Id,
                    0, // Group ID not in HistorySummary - would need to add if needed
                    h.GroupName,
                    null, // Role ID not in summary
                    h.RoleName,
                    h.Pingvinpoeng,
                    h.Semester,
                    h.ContractSigned
                ))
                .ToList();

            return Ok(uniqueGroups);
        }

        #endregion

        #region Personal Kort (Card) Operations

        /// <summary>
        /// Creates a new kort (card) for a personal
        /// THIN: 4 lines - uses service layer
        /// </summary>
        [HttpPost]
        [Route("api/personal/addkort")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddKort([FromBody] PersonalKortAddModel model)
        {
            var kortId = await _personalKortService.CreateKort(model.id_personal, model.kortnummer);
            return Ok(kortId);
        }

        /// <summary>
        /// Gets a kort by ID
        /// THIN: 4 lines - uses service layer
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personal/getkort/{id:int}")]
        [Authorize]
        public async Task<IActionResult> GetKortById(int id)
        {
            var kort = await _personalKortService.GetKortById(id);
            if (kort == null) return NotFound();
            return Ok(kort);
        }

        /// <summary>
        /// Gets all kort for a personal
        /// THIN: 3 lines - uses service layer
        /// </summary>
        [HttpGet("{personalId:int}")]
        [Route("api/personal/getallkort/{personalId:int}")]
        [Authorize]
        public async Task<IActionResult> GetAllKort(int personalId)
        {
            var kortList = await _personalKortService.GetAllKortForPerson(personalId);
            return Ok(kortList);
        }

        /// <summary>
        /// Removes a kort by ID
        /// THIN: 7 lines - uses service layer
        /// </summary>
        [HttpGet("{kortId:int}")]
        [Route("api/personal/removekort/{kortId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> RemoveKort(int kortId)
        {
            try
            {
                await _personalKortService.DeleteKort(kortId);
                return Ok();
            }
            catch (KeyNotFoundException)
            {
                return NotFound(EntityDoesNotExist);
            }
        }

        /// <summary>
        /// Gets personal kort information for the currently logged-in user
        /// THIN: 8 lines - uses service layer
        /// REMOVED: 50+ lines of complex LINQ queries with Include, manual pingvinpoeng calculation
        /// Route: /api/personalkort (maintains backward compatibility)
        /// </summary>
        [HttpGet]
        [Route("api/personalkort")]
        [Authorize(Policy = AuthConstants.Frivillig)]
        public async Task<IActionResult> GetKort()
        {
            var user = await _userManager.FindByNameAsync(User.Identity?.Name);
            if (user == null || user.Email == null)
                return BadRequest("User not found or has no email");

            var kortInfo = await _personalKortService.GetKortInfoForUser(user.Email);
            if (kortInfo == null)
                return BadRequest("There is no personalKort for your user.");

            return Ok(kortInfo);
        }

        #endregion

        #region Personal Bilde (Image) Operations

        /// <summary>
        /// Uploads or updates a personal image to Azure Blob Storage
        /// Route: /api/personalbilde/upload/{personalId} (maintains backward compatibility)
        /// </summary>
        [HttpPost("{personalId:int}")]
        [Route("api/personalbilde/upload/{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> UploadImage(int personalId)
        {
            var filename = "INVALID_PATH";
            var entityExists = false;

            var bilde = await _bildeDbSet.FindAsync(personalId);
            if (bilde != null)
            {
                entityExists = true;
                filename = bilde.sha1;
                if (System.IO.File.Exists(ImageDirectory + "/" + filename + "." + bilde.filetype))
                {
                    System.IO.File.Delete(filename);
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

            var fileExtension = await UploadHttpFormFileToAzure(filename);
            if (fileExtension != null)
            {
                if (!entityExists)
                {
                    await _bildeDbSet.AddAsync(new Personal_Bilde(personalId, filename, fileExtension.Substring(1)));
                    var result = await _context.SaveChangesAsync();
                    if (result == 0)
                    {
                        System.IO.File.Delete(ImageDirectory + "/" + filename + fileExtension);
                        return BadRequest(UnknownError);
                    }
                }
                else
                {
                    bilde.filetype = fileExtension.Substring(1);
                    await _context.SaveChangesAsync();
                }
                return Ok();
            }
            return BadRequest(UnknownError);
        }

        /// <summary>
        /// Gets a personal image with SAS token from Azure Blob Storage
        /// Route: /api/personalbilde/getbilde/{personalId}/{thumb} (maintains backward compatibility)
        /// </summary>
        [HttpGet("{personalId:int}/{thumb:bool}")]
        [Route("api/personalbilde/getbilde/{personalId:int}/{thumb:bool}")]
        [Authorize]
        public async Task<ActionResult<Image>> GetBilde(int personalId, bool thumb)
        {
            try
            {
                var sasUrl = await _personalBildeService.GetImageSasFromPersonalId(personalId);
                if (sasUrl == null) return NotFound(EntityDoesNotExist);

                return Ok(sasUrl);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Failed to get image");
                return BadRequest(UnknownError + " " + e.Message);
            }
        }

        /// <summary>
        /// Removes a personal image from Azure Blob Storage
        /// Route: /api/personalbilde/remove/{personalId} (maintains backward compatibility)
        /// </summary>
        [HttpGet("{personalId:int}")]
        [Route("api/personalbilde/remove/{personalId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult RemoveImage(int personalId)
        {
            var bilde = _bildeDbSet.Find(personalId);

            // Check if entity exists
            if (bilde == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            var filePath = ImageDirectory + "/" + bilde.sha1 + "." + bilde.filetype;
            var thumbPath = ImageDirectory + "/" + bilde.sha1 + "THUMB." + bilde.filetype;
            System.IO.File.Delete(filePath);
            System.IO.File.Delete(thumbPath);
            _bildeDbSet.Remove(bilde);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        /// <summary>
        /// Uploads to Azure Blob Storage and returns the file extension
        /// </summary>
        private async Task<string?> UploadHttpFormFileToAzure(string fileName)
        {
            string? fileExtension = null;
            if (ModelState.IsValid)
            {
                var image = HttpContext.Request.Form.Files.FirstOrDefault();
                if (image != null && image.Length > 0)
                {
                    fileExtension = Path.GetExtension(image.FileName);
                    var imageName = fileName + fileExtension;

                    await _personalBildeService.UploadImage(imageName, image);
                }
            }
            else
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                foreach (var error in errors)
                {
                    _logger.LogError("ModelValue is invalid, {ErrorMsg}", error.ErrorMessage);
                }
            }

            return fileExtension;
        }

        #endregion

        #region Personal Fil (File) Operations

        /// <summary>
        /// Uploads a file for a personal
        /// Route: /api/personalfil/upload/{personalId} (maintains backward compatibility)
        /// </summary>
        [HttpPost("{personalId:int}")]
        [Route("api/personalfil/upload/{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> UploadFile(int personalId)
        {
            return await PerformUpload(personalId, null);
        }

        /// <summary>
        /// Uploads a file for a personal with group association
        /// Route: /api/personalfil/uploadtogruppe/{personalId}/{gruppeId} (maintains backward compatibility)
        /// </summary>
        [HttpPost("{personalId:int}/{gruppeId:int}")]
        [Route("api/personalfil/uploadtogruppe/{personalId:int}/{gruppeId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> UploadFileToGruppe(int personalId, int gruppeId)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(gruppeId)) return Forbidden();

            if (_context.historie.Where(x => x.id_personal == personalId && x.id_gruppe == gruppeId).Count() > 0)
            {
                return await PerformUpload(personalId, gruppeId);
            }
            else
            {
                return BadRequest("Personal har ikke historikk i gitt gruppe.");
            }
        }

        /// <summary>
        /// Replaces an existing file
        /// Route: /api/personalfil/replace/{id} (maintains backward compatibility)
        /// </summary>
        [HttpPost("{id:int}")]
        [Route("api/personalfil/replace/{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> ReplaceFile(int id)
        {
            var file = HttpContext.Request.Form.Files[0];
            var fil = _filDbSet.Find(id);

            if (fil != null)
            {
                if (fil.gruppekobling.HasValue)
                {
                    var id_gruppe = fil.gruppekobling ?? default(int);
                    if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))
                    {
                        return Forbidden();
                    }
                }

                return await PerformReplacement(fil, file);
            }

            return NotFound(EntityDoesNotExist);
        }

        /// <summary>
        /// Gets all files for a personal
        /// Route: /api/personalfil/getallavailable/{personalId} (maintains backward compatibility)
        /// </summary>
        [HttpGet("{personalId:int}")]
        [Route("api/personalfil/getallavailable/{personalId:int}")]
        [Authorize]
        public List<PersonalFil> GetAllFilesAvailable(int personalId)
        {
            return _filDbSet.Where(entity => (entity.id_personal == personalId)).ToList();
        }

        /// <summary>
        /// Gets a file by ID
        /// Route: /api/personalfil/getfile/{id} (maintains backward compatibility)
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personalfil/getfile/{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> GetFile(int id)
        {
            var fil = _filDbSet.Find(id);

            if (fil != null)
            {
                if (fil.gruppekobling.HasValue)
                {
                    var id_gruppe = fil.gruppekobling ?? default(int);
                    if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))

                        return Forbidden();
                }

                return RetrieveFile(fil);
            }

            return NoContent();
        }

        /// <summary>
        /// Removes a file by ID
        /// Route: /api/personalfil/remove/{id} (maintains backward compatibility)
        /// </summary>
        [HttpGet("{id:int}")]
        [Route("api/personalfil/remove/{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> RemoveFile(int id)
        {
            var fil = _filDbSet.Find(id);

            // Check if entity exists
            if (fil != null)
            {
                if (fil.gruppekobling.HasValue)
                {
                    var id_gruppe = fil.gruppekobling ?? default(int);
                    if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))
                    {
                        return Forbidden();
                    }
                }

                return DeleteFile(fil);
            }

            return NotFound(EntityDoesNotExist);
        }

        /// <summary>
        /// Removes unused files from the file system
        /// Route: /api/personalfil/removeunused (maintains backward compatibility)
        /// </summary>
        [HttpGet]
        [Route("api/personalfil/removeunused")]
        public IActionResult RemoveUnusedFiles()
        {
            return DeleteUnusedFiles();
        }

        // Private helper methods for file operations
        private async Task<IActionResult> PerformUpload(int personalId, int? gruppeId)
        {
            var file = HttpContext.Request.Form.Files[0];

            // Find/create the directory for the person
            var directory = Path.Combine(FileDirectory, personalId.ToString());
            Directory.CreateDirectory(directory);

            var fil = new PersonalFil(personalId, gruppeId, file.FileName, System.IO.Path.GetExtension(file.FileName).Substring(1));
            if (!_filDbSet.Where(x => x.id_personal == personalId && x.filename == fil.filename).Any())
            {
                if (await UploadFileInternal(file, directory))
                {
                    _filDbSet.Add(fil);
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        System.IO.File.Delete(Path.Combine(directory, file.FileName));
                        return BadRequest(UnknownError);
                    }
                    return Ok(fil.id);
                }
            }
            else
            {
                return BadRequest("Filnavn finnes allerede for person. Forsøk å laste opp en fil med et annet navn.");
            }

            return BadRequest("Upload failed");
        }

        private async Task<IActionResult> PerformReplacement(PersonalFil fil, IFormFile file)
        {
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            System.IO.File.Delete(Path.Combine(directory, fil.filename + "." + fil.filetype));
            if (await UploadFileInternal(file, directory))
            {
                fil.filename = file.FileName;
                fil.filetype = Path.GetExtension(file.FileName).Substring(1);
                _filDbSet.Update(fil);
                var result = _context.SaveChanges();
                if (result == 0)
                {
                    System.IO.File.Delete(Path.Combine(directory, file.FileName + System.IO.Path.GetExtension(file.FileName)));
                    return BadRequest(UnknownError);
                }
                return Ok();
            }
            return BadRequest("Upload failed");
        }

        private async Task<bool> UploadFileInternal(IFormFile file, string directory)
        {
            var result = false;
            if (file != null && file.Length > 0)
            {
                var ext = Path.GetExtension(file.FileName);
                var filePath = Path.Combine(directory, file.FileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                    result = true;
                }
            }
            else
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
            }

            return result;
        }

        private IActionResult RetrieveFile(PersonalFil fil)
        {
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            var filePath = Path.Combine(directory, fil.filename);

            if (!Path.GetExtension(filePath).Equals("." + fil.filetype))
            {
                filePath += "." + fil.filetype;
            }

            if (System.IO.File.Exists(filePath))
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

                    var personalName = _context.personal.Find(fil.id_personal).GetFullName();

                    var result = new FileContentResult(System.IO.File.ReadAllBytes(filePath), typeOut)
                    {
                        FileDownloadName = personalName + " - " + fil.filename
                    };
                    return result;
                }
                catch (Exception e)
                {
                    return BadRequest(e);
                }
            }

            return Ok();
        }

        private IActionResult DeleteFile(PersonalFil fil)
        {
            // Remove entity and check for failure
            var directory = Path.Combine(FileDirectory, fil.id_personal.ToString());
            var filePath = Path.Combine(directory, fil.filename + "." + fil.filetype);
            System.IO.File.Delete(filePath);
            _filDbSet.Remove(fil);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        private IActionResult DeleteUnusedFiles()
        {
            var directories = Directory.GetDirectories(FileDirectory).ToList();
            foreach (var directory in directories)
            {
                var userId = Int32.Parse(directory.Split(Path.DirectorySeparatorChar).Last());
                var files = Directory.GetFiles(directory);
                foreach (var filepath in files)
                {
                    var filename = filepath.Split(Path.DirectorySeparatorChar).Last();
                    var filetype = filename.Split('.').Last();
                    if (!DB_Contains(userId, filename, filetype))
                    {
                        System.IO.File.Delete(filepath);
                    }
                }
            }

            return Ok();
        }

        private bool DB_Contains(int userId, string filename, string filetype)
        {
            var result = false;
            foreach (var fil in _filDbSet)
            {
                if (fil.id_personal == userId && fil.filename == filename && fil.filetype == filetype)
                {
                    Console.Write(fil.id_personal + userId + fil.filename + filename + fil.filetype + filetype);
                    result = true;
                    break;
                }
            }
            return result;
        }

        #endregion

        #region DTO Mapping Helpers

        /// <summary>
        /// Maps old PersonalAddModel (API contract) to new CreatePersonalRequest (service contract)
        /// Keeps backward compatibility while using clean service layer
        /// </summary>
        private CreatePersonalRequest MapToCreateRequest(PersonalAddModel model)
        {
            return new CreatePersonalRequest
            {
                FirstName = model.fornavn,
                LastName = model.etternavn,
                Email = model.epost,
                Gender = model.kjonn,
                Phone = model.telefon,
                BirthDate = string.IsNullOrEmpty(model.fodselsdato) ? null : DateTime.Parse(model.fodselsdato),
                StreetAddress = model.gateadresse,
                PostalCode = model.postnummerid
            };
        }

        /// <summary>
        /// Maps old PersonalUpdateModel (API contract) to new UpdatePersonalRequest (service contract)
        /// Keeps backward compatibility while using clean service layer
        /// </summary>
        private UpdatePersonalRequest MapToUpdateRequest(PersonalUpdateModel model)
        {
            return new UpdatePersonalRequest
            {
                Id = model.id,
                FirstName = model.fornavn,
                LastName = model.etternavn,
                Email = model.epost,
                Gender = model.kjonn,
                Phone = model.telefon,
                BirthDate = string.IsNullOrEmpty(model.fodselsdato) ? null : DateTime.Parse(model.fodselsdato),
                StreetAddress = model.gateadresse,
                PostalCode = model.postnummerid
            };
        }

        /// <summary>
        /// Maps PersonalDetails (service DTO) to legacy Personal entity for backward compatibility
        /// TODO: Frontend should migrate to use PersonalDetails directly
        /// </summary>
        private Personal MapToLegacyPersonalModel(PersonalDetails details)
        {
            return new Personal
            {
                id = details.Id,
                fornavn = details.FirstName,
                etternavn = details.LastName,
                epost = details.Email,
                telefon = details.Phone,
                fodselsdato = details.BirthDate,
                kjonn = details.Gender,
                gateadresse = details.StreetAddress,
                postnummerid = details.PostalCode,
                opprettet = details.CreatedAt
            };
        }

        /// <summary>
        /// Maps PersonalSummary (service DTO) to legacy PersonalListItemModel for backward compatibility
        /// TODO: Frontend should migrate to use PersonalSummary directly
        /// </summary>
        private PersonalListItemModel MapToPersonalListItemModel(PersonalSummary summary)
        {
            return new PersonalListItemModel(
                summary.Id,
                summary.FullName.Split(' ').FirstOrDefault() ?? "",  // FirstName
                summary.FullName.Split(' ').LastOrDefault() ?? "",   // LastName
                summary.BirthDate,
                summary.Phone
            );
        }

        #endregion
    }
}
