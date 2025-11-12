using KvarteretBackend.Authorization;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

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
            ILoggerFactory loggerFactory)
        {
            _userManager = userManager;
            _authService = authService;
            _logger = loggerFactory.CreateLogger<KvarteretController>();
        }

        #region Helpers

        [NonAction]
        public async Task<bool> GroupAdminIsAuthorized(int groupId)
        {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);

            var isAuthorized = await _authService.AuthorizeAsync(User, requirement: new GruppeadminRequirement(user.Id, groupId), resource: null);

            return isAuthorized.Succeeded;
        }

        [NonAction]
        public async Task<int> GetCurrentUserIdAsync()
        {
            // Preferred: resolve from current principal's username to numeric id
            var username = User?.Identity?.Name;
            if (!string.IsNullOrEmpty(username))
            {
                var user = await _userManager.FindByNameAsync(username);
                if (user != null) return user.Id;
            }

            // Fallback: try nameidentifier claim if present and numeric
            var userIdClaim = User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                return userId;
            }
            return 0;
        }

        protected void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        protected IActionResult Forbidden()
        {
            return StatusCode(403);
        }

        protected IActionResult Forbidden(object value)
        {
            return StatusCode(403, value);
        }

        #endregion
    }
}