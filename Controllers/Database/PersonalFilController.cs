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

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalFilController : DatabaseController
    {
        private DbSet<PersonalFil> _dbSet;
        private const string FILE_DIRECTORY = "files";
        private DebugController authorizor;

        public PersonalFilController(KvarteretDbContext context, IAuthorizationService authService, UserManager<User> userManager) : base(context)
        {
            this._dbSet = _context.Personal_Fil;
            authorizor = new DebugController(authService, userManager);
        }

        [HttpPost("{personalId:int}")]
        public async Task<IActionResult> Upload(int personalId)
        {
            return await PerformUpload(personalId, null);
        }

        [HttpPost("{personalId:int}/{gruppeId:int}")]
        public async Task<IActionResult> UploadToGruppe(int personalId, int gruppeId)
        {
            if (authorizor.PingGroupAsGruppeadmin(gruppeId).Result is OkResult)
            {
                if (_context.Historie.Where(x => x.id_personal == personalId && x.id_gruppe == gruppeId).Count() > 0)
                {
                    return await PerformUpload(personalId, gruppeId);
                }
                else
                {
                    return BadRequest("Personal har ikke historikk i gitt gruppe");
                }
            }
            else
            {
                return Forbidden();
            }
        }

        [HttpPost("{id:int}")]
        public async Task<IActionResult> Replace(int id)
        {
            var file = HttpContext.Request.Form.Files[0];
            PersonalFil fil = _dbSet.Find(id);
            if (fil != null)
            {
                if (fil.gruppekobling.HasValue && authorizor.PingGroupAsGruppeadmin(fil.gruppekobling.Value).Result is OkResult)
                {
                    await PerformReplacement(fil, file);
                }
                else
                {
                    return Forbidden();
                }
            }
            return BadRequest("Trying to replace nonexistent file");
        }

        [HttpGet("{personalId:int}")]
        public List<PersonalFil> GetAllAvailable(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId) && 
                entity.gruppekobling.HasValue &&
                authorizor.PingGroupAsGruppeadmin(entity.gruppekobling.Value).Result is OkResult).ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult GetFile(int id)
        {
            PersonalFil fil = _dbSet.Find(id);
            if (fil != null)
            {
                if (fil.gruppekobling.HasValue)
                {
                    if (authorizor.PingGroupAsGruppeadmin(fil.gruppekobling.Value).Result is OkResult)
                    {
                        return RetrieveFile(fil);
                    }
                    else
                    {
                        return Forbidden();
                    }
                }
                return RetrieveFile(fil);
            }
            return NoContent();
        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            PersonalFil fil = _dbSet.Find(id);
            // Check if entity exists
            if (fil == null) return NotFound(EntityDoesNotExist);
            if (fil.gruppekobling.HasValue && authorizor.PingGroupAsGruppeadmin(fil.gruppekobling.Value).Result is OkResult)
            {
                return DeleteFile(fil);
            }
            return Forbidden();
        }

        private async Task<IActionResult> PerformUpload(int personalId, int? gruppeId)
        {
            var file = HttpContext.Request.Form.Files[0];
            string directory = FILE_DIRECTORY + "/" + personalId;
            Directory.CreateDirectory(directory);
            PersonalFil fil = new PersonalFil(personalId, gruppeId, file.FileName, System.IO.Path.GetExtension(file.FileName).Substring(1));
            if (_dbSet.Where(x => x.id_personal == personalId && x.filename == fil.filename).Count() == 0)
            {
                if (await UploadFile(file, directory))
                {
                    _dbSet.Add(fil);
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        System.IO.File.Delete(directory + "/" + file.FileName + System.IO.Path.GetExtension(file.FileName));
                        return BadRequest(UnknownError);
                    }
                    return Ok();
                }
            }
            else
            {
                return BadRequest("Filnavn finnes allerede for Person. Forsøk å laste opp en fil med et annet navn");
            }
            return BadRequest("Upload failed");
        }

        private async Task<IActionResult> PerformReplacement(PersonalFil fil, IFormFile file)
        {
            string directory = FILE_DIRECTORY + "/" + fil.id_personal;
            System.IO.File.Delete(directory + "/" + fil.filename + "." + fil.filetype);
            if (await UploadFile(file, directory))
            {
                fil.filename = file.FileName;
                fil.filetype = System.IO.Path.GetExtension(file.FileName).Substring(1);
                _dbSet.Update(fil);
                var result = _context.SaveChanges();
                if (result == 0)
                {
                    System.IO.File.Delete(directory + "/" + file.FileName + System.IO.Path.GetExtension(file.FileName));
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
                string ext = System.IO.Path.GetExtension(file.FileName);
                string filePath = directory + "/" + file.FileName + ext;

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
            string directory = FILE_DIRECTORY + "/" + fil.id_personal;
            string filePath = directory + "/" + fil.filename + "." + fil.filetype;
            if (System.IO.File.Exists(filePath))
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

                string personalName = _context.Personal.Find(fil.id_personal).GetFullName();

                FileContentResult result = new FileContentResult(System.IO.File.ReadAllBytes(filePath), typeOut)
                {
                    FileDownloadName = personalName + fil.filename
                };
                return result;
            }
            return NoContent();
        }

        private IActionResult DeleteFile(PersonalFil fil)
        {
            // Remove entity and check for failure
            string directory = FILE_DIRECTORY + "/" + fil.id_personal;
            string filePath = directory + "/" + fil.filename + "." + fil.filetype;
            System.IO.File.Delete(filePath);
            _dbSet.Remove(fil);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);
            return Ok();
        }
    }
}
