using KvarteretBackend.Application.Services;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    /// <summary>
    /// Handles file uploads and downloads for personnel.
    /// </summary>
    [Route("api/[controller]/[action]")]
    public class PersonalFilController : DatabaseController
    {
        private readonly IFilManagementService _filService;

        public PersonalFilController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IFilManagementService filService) : base(context, userManager, authService, loggerFactory)
        {
            _filService = filService;
        }

        /// <summary>
        /// Uploads a file for a person.
        /// </summary>
        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            var file = HttpContext.Request.Form.Files.FirstOrDefault();
            var fileId = await _filService.UploadFile(personalId, null, file);
            return Ok(new { id = fileId });
        }

        /// <summary>
        /// Uploads a file for a person scoped to a group.
        /// </summary>
        [HttpPost("{personalId:int}/{gruppeId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> UploadToGruppe(int personalId, int gruppeId)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(gruppeId)) return Forbidden();

            if (!await _filService.PersonHasHistoryInGroup(personalId, gruppeId))
            {
                return BadRequest("Personal har ikke historikk i gitt gruppe.");
            }

            var file = HttpContext.Request.Form.Files.FirstOrDefault();
            var fileId = await _filService.UploadFile(personalId, gruppeId, file);
            return Ok(new { id = fileId });
        }

        /// <summary>
        /// Replaces an existing file by id.
        /// </summary>
        [HttpPost("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Replace(int id)
        {
            var fil = await _filService.GetFileById(id);
            if (fil == null)
            {
                return NotFound(EntityDoesNotExist);
            }

            if (fil.gruppekobling.HasValue)
            {
                var id_gruppe = fil.gruppekobling.Value;
                if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))
                {
                    return Forbidden();
                }
            }

            var file = HttpContext.Request.Form.Files.FirstOrDefault();
            await _filService.ReplaceFile(id, file);
            return Ok();
        }

        /// <summary>
        /// Lists all files for a person.
        /// </summary>
        [HttpGet("{personalId:int}")]
        [Authorize]
        public async Task<List<PersonalFil>> GetAllAvailable(int personalId)
        {
            return await _filService.GetAllFilesForPerson(personalId);
        }

        /// <summary>
        /// Downloads a file by id.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> GetFile(int id)
        {
            var fil = await _filService.GetFileById(id);
            if (fil == null)
            {
                return NoContent();
            }

            if (fil.gruppekobling.HasValue)
            {
                var id_gruppe = fil.gruppekobling.Value;
                if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))
                {
                    return Forbidden();
                }
            }

            var fileStream = await _filService.GetFileStream(fil);
            if (fileStream == null)
            {
                return NotFound("File not found on disk");
            }

            var contentType = fil.filetype switch
            {
                "jpg" => "image/jpeg",
                "jpeg" => "image/jpeg",
                "png" => "image/png",
                "pdf" => "application/pdf",
                _ => "application/octet-stream"
            };

            return File(fileStream, contentType, fil.filename);
        }

        /// <summary>
        /// Deletes a file by id.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var fil = await _filService.GetFileById(id);
            if (fil == null)
            {
                return NotFound(EntityDoesNotExist);
            }

            if (fil.gruppekobling.HasValue)
            {
                var id_gruppe = fil.gruppekobling.Value;
                if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))
                {
                    return Forbidden();
                }
            }

            await _filService.DeleteFile(id);
            return Ok();
        }

        /// <summary>
        /// Deletes orphaned files on disk that are not in the database.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> RemoveUnused()
        {
            var count = await _filService.RemoveUnusedFiles();
            return Ok(new { removedCount = count });
        }
    }
}
