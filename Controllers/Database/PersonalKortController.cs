using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using KvarteretBackend.Authorization;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]")]
    public class PersonalKortController : DatabaseController
    {
        private readonly IPersonalKortInfoService _personalKortInfoService;

        public PersonalKortController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IPersonalKortInfoService personalKortInfoService) : base(context, userManager, authService, loggerFactory)
        {
            _personalKortInfoService = personalKortInfoService;
        }

        // api/personalkort
        [HttpGet]
        [Authorize(Policy = AuthConstants.Frivillig)]
        public async Task<IActionResult> Get()
        {
            var result = await _personalKortInfoService.GetForUserAsync(User.Identity.Name);
            return result.Result == ServiceResultType.Ok ? Ok(result.Value) : ToActionResult(result);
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
