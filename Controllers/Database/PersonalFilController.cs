using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using KvarteretBackend.Controllers.Identity;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalFilController : DatabaseController
    {
        private readonly DbSet<PersonalFil> _dbSet;
        private IHostingEnvironment _hostingEnvironment;
        private string FILE_DIRECTORY = "files";

        public PersonalFilController(
            IHostingEnvironment environment,
            KvarteretDbContext context,
            UserManager<User> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this.CreateDirectory();
            this._hostingEnvironment = environment;
            this._dbSet = _context.personal_fil;
        }

        private void CreateDirectory()
        {
            if (!Directory.Exists(FILE_DIRECTORY))
            {
                Directory.CreateDirectory(FILE_DIRECTORY);
            }
        }

        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            return await PerformUpload(personalId, null);
        }

        [HttpPost("{personalId:int}/{gruppeId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> UploadToGruppe(int personalId, int gruppeId)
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

        [HttpPost("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Replace(int id)
        {
            var file = HttpContext.Request.Form.Files[0];
            PersonalFil fil = _dbSet.Find(id);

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

        [HttpGet("{personalId:int}")]
        [Authorize]
        public List<PersonalFil> GetAllAvailable(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId)).ToList();
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> GetFile(int id)
        {
            PersonalFil fil = _dbSet.Find(id);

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

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            PersonalFil fil = _dbSet.Find(id);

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

        [HttpGet]
        public async Task<IActionResult> RemoveUnused()
        {
            return DeleteUnusedFiles();
        }

        private async Task<IActionResult> PerformUpload(int personalId, int? gruppeId)
        {
            var file = HttpContext.Request.Form.Files[0];

            // Find/create the directory for the person
            string directory = Path.Combine(FILE_DIRECTORY, personalId.ToString());
            Directory.CreateDirectory(directory);
            
            PersonalFil fil = new PersonalFil(personalId, gruppeId, file.FileName, System.IO.Path.GetExtension(file.FileName).Substring(1));
            if (!_dbSet.Where(x => x.id_personal == personalId && x.filename == fil.filename).Any())
            {
                if (await UploadFile(file, directory))
                {
                    _dbSet.Add(fil);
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
            string directory = Path.Combine(FILE_DIRECTORY, fil.id_personal.ToString());
            System.IO.File.Delete(Path.Combine(directory, fil.filename + "." + fil.filetype));
            if (await UploadFile(file, directory))
            {
                fil.filename = file.FileName;
                fil.filetype = Path.GetExtension(file.FileName).Substring(1);
                _dbSet.Update(fil);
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

        private async Task<bool> UploadFile(IFormFile file, string directory)
        {
            bool result = false;
            if (file != null && file.Length > 0)
            {
                string ext = Path.GetExtension(file.FileName);
                string filePath = Path.Combine(directory, file.FileName);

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
            string directory = Path.Combine(FILE_DIRECTORY, fil.id_personal.ToString());
            string filePath = Path.Combine(directory, fil.filename);

            if (!Path.GetExtension(filePath).Equals("." + fil.filetype))
            {
                filePath += "." + fil.filetype;
            }

            if (System.IO.File.Exists(filePath))
            {
                try
                {
                    string typeOut = "image/jpeg";
                    if (fil.filetype == "png")
                    {
                        typeOut = "image/png";
                    }
                    if (fil.filetype == "pdf")
                    {
                        typeOut = "application/pdf";
                    }

                    string personalName = _context.personal.Find(fil.id_personal).GetFullName();

                    FileContentResult result = new FileContentResult(System.IO.File.ReadAllBytes(filePath), typeOut)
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
            string directory = Path.Combine(FILE_DIRECTORY, fil.id_personal.ToString());
            string filePath = Path.Combine(directory, fil.filename + "." + fil.filetype);
            System.IO.File.Delete(filePath);
            _dbSet.Remove(fil);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        private IActionResult DeleteUnusedFiles()
        {
            var directories = Directory.GetDirectories(FILE_DIRECTORY).ToList();
            foreach (var directory in directories) {
                var userId = Int32.Parse(directory.Split('\\').Last());
                //return Ok(userId);
                var files = Directory.GetFiles(directory);
                foreach (var filepath in files)
                {
                    var filename = filepath.Split('\\').Last();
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
            foreach (var fil in _dbSet)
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

    }
}
