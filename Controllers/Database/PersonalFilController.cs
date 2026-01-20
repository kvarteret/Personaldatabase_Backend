using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalFilController : DatabaseController
    {
        private readonly IPersonalFilService _personalFilService;
        private IHostingEnvironment _hostingEnvironment;

        public PersonalFilController(
            IHostingEnvironment environment,
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IPersonalFilService personalFilService) : base(context, userManager, authService, loggerFactory)
        {
            _hostingEnvironment = environment;
            _personalFilService = personalFilService;
        }

        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            var file = HttpContext.Request.Form.Files.FirstOrDefault();
            var result = await _personalFilService.UploadAsync(personalId, null, file);
            return ToActionResult(result);
        }

        [HttpPost("{personalId:int}/{gruppeId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> UploadToGruppe(int personalId, int gruppeId)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(gruppeId)) return Forbidden();

            if (!await _personalFilService.PersonalHasHistorieInGroupAsync(personalId, gruppeId))
            {
                return BadRequest("Personal har ikke historikk i gitt gruppe.");
            }

            var file = HttpContext.Request.Form.Files.FirstOrDefault();
            var result = await _personalFilService.UploadAsync(personalId, gruppeId, file);
            return ToActionResult(result);
        }

        [HttpPost("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Replace(int id)
        {
            var file = HttpContext.Request.Form.Files.FirstOrDefault();
            var fil = await _personalFilService.GetByIdAsync(id);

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

                var result = await _personalFilService.ReplaceAsync(fil, file);
                return ToActionResult(result);
            }

            return NotFound(EntityDoesNotExist);
        }

        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<PersonalFil>> GetAllAvailable(int personalId) =>
            _personalFilService.GetAllAvailableAsync(personalId);

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> GetFile(int id)
        {
            var fil = await _personalFilService.GetByIdAsync(id);

            if (fil != null)
            {
                if (fil.gruppekobling.HasValue)
                {
                    var id_gruppe = fil.gruppekobling ?? default(int);
                    if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))

                        return Forbidden();
                }

                var result = await _personalFilService.GetFileAsync(fil);
                if (result.Result == ServiceResultType.Ok && result.Value != null)
                {
                    return result.Value;
                }
                return ToActionResult(result);
            }

            return NoContent();
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var fil = await _personalFilService.GetByIdAsync(id);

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

                var result = await _personalFilService.RemoveAsync(fil);
                return ToActionResult(result);
            }

            return NotFound(EntityDoesNotExist);
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUnused()
        {
            var result = await _personalFilService.RemoveUnusedAsync();
            return ToActionResult(result);
        }

        private IActionResult ToActionResult(ServiceResult result)
        {
            return result.Result switch
            {
                ServiceResultType.Ok => Ok(),
                ServiceResultType.NotFound => NotFound(result.Error ?? EntityDoesNotExist),
                ServiceResultType.Conflict => Conflict(result.Error ?? EntityAlreadyExists),
                ServiceResultType.Forbidden => result.Error == null ? Forbidden() : Forbidden(result.Error),
                _ => BadRequest(result.Error ?? UnknownError)
            };
        }

        private IActionResult ToActionResult<T>(ServiceResult<T> result)
        {
            return result.Result switch
            {
                ServiceResultType.Ok => Ok(result.Value),
                ServiceResultType.NotFound => NotFound(result.Error ?? EntityDoesNotExist),
                ServiceResultType.Conflict => Conflict(result.Error ?? EntityAlreadyExists),
                ServiceResultType.Forbidden => result.Error == null ? Forbidden() : Forbidden(result.Error),
                _ => BadRequest(result.Error ?? UnknownError)
            };
        }
    }
}
