using KvarteretBackend.Application.Services;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using KvarteretBackend.Authorization;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    /// <summary>
    /// Provides personal kort information for the current user.
    /// </summary>
    [Route("api/[controller]")]
    public class PersonalKortController : DatabaseController
    {
        private readonly IPersonalKortService _personalKortService;

        public PersonalKortController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IPersonalKortService personalKortService) : base(context, userManager, authService, loggerFactory)
        {
            _personalKortService = personalKortService;
        }

        // api/personalkort
        /// <summary>
        /// Gets kort info for the authenticated user.
        /// </summary>
        [HttpGet]
        [Authorize(Policy = AuthConstants.Frivillig)]
        public async Task<IActionResult> Get()
        {
            // Get user email from username
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            if (user == null)
            {
                return BadRequest("User not found");
            }

            // Call new service with email
            var kortInfo = await _personalKortService.GetKortInfoForUser(user.Email);

            if (kortInfo == null)
            {
                return BadRequest("There is no personalKort for your user.");
            }

            return Ok(kortInfo);
        }
    }
}
