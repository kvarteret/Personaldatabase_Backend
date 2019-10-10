using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Controllers
{
    public class KvarteretController : Controller
    {
        protected const string EntityAlreadyExists = "409: An entity with this username already exist.";
        protected const string EntityDoesNotExist = "404: No entity with this ID exist.";
        protected const string ErrorsInJSONInput = "400: Errors in JSON input.";
        protected const string UnknownError = "400: Unknown Error.";

        protected readonly UserManager<ApplicationUser> _userManager;
        protected readonly IAuthorizationService _authService;
        protected readonly ILogger _logger;

        public KvarteretController(
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base()
        {
            this._userManager = userManager;
            this._authService = authService;
            this._logger = loggerFactory.CreateLogger<KvarteretController>();
        }

        #region Helpers

        public async Task<bool> GroupAdminIsAuthorized(int groupId) {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            
            var isAuthorized = await _authService.AuthorizeAsync(User, requirement: new GruppeadminRequirement(user.Id, groupId), resource: null);

            return isAuthorized.Succeeded;
        }
        
        protected void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        protected IActionResult Conflict() {
            return StatusCode(409);
        }

        protected IActionResult Conflict(object value) {
            return StatusCode(409, value);
        }

        protected IActionResult Forbidden() {
            return StatusCode(403);
        }

        protected IActionResult Forbidden(object value) {
            return StatusCode(403, value);
        }

        #endregion
    }
}