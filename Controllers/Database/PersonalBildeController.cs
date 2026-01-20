#nullable enable
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalBildeController : DatabaseController
    {
        private readonly IPersonalBildeAppService _personalBildeAppService;

        public PersonalBildeController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IPersonalBildeAppService personalBildeAppService) : base(context, userManager, authService, loggerFactory)
        {
            _personalBildeAppService = personalBildeAppService;
        }

        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            var image = HttpContext.Request.Form.Files.FirstOrDefault();
            var result = await _personalBildeAppService.UploadAsync(personalId, image);
            return ToActionResult(result);
        }

        [HttpGet("{personalId:int}/{thumb:bool}")]
        [Authorize]
        public async Task<ActionResult<Image>> GetBilde(int personalId, bool thumb)
        {
            try
            {
                var result = await _personalBildeAppService.GetBildeAsync(personalId);
                return ToImageActionResult(result);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Failed to get image");
                return BadRequest(UnknownError + " " + e.Message);
            }
        }

        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int personalId)
        {
            var result = await _personalBildeAppService.RemoveAsync(personalId);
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

        private ActionResult<Image> ToImageActionResult(ServiceResult<Image> result)
        {
            return result.Result switch
            {
                ServiceResultType.Ok => Ok(result.Value),
                ServiceResultType.NotFound => NotFound(result.Error ?? EntityDoesNotExist),
                ServiceResultType.Conflict => Conflict(result.Error ?? EntityAlreadyExists),
                ServiceResultType.Forbidden => result.Error == null ? StatusCode(403) : StatusCode(403, result.Error),
                _ => BadRequest(result.Error ?? UnknownError)
            };
        }
    }
}
