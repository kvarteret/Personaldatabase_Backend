using KvarteretBackend.Application.Services.Personal;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using KvarteretBackend.Authorization;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Personal
{
    /// <summary>
    /// Provides personal kort information for the current user.
    /// </summary>
    [Route("api/[controller]")]
    public class PersonalKortController : DatabaseController
    {
        private readonly IPersonalKortService _personalKortService;

        public PersonalKortController(
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IPersonalKortService personalKortService) : base(userManager, authService, loggerFactory)
        {
            _personalKortService = personalKortService;
        }

        /// <summary>
        /// Gets kort info for the authenticated user.
        /// </summary>
        [HttpGet]
        [Authorize(Policy = AuthConstants.Frivillig)]
        public async Task<IActionResult> Get()
        {
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            if (user == null)
            {
                return BadRequest("User not found");
            }

            var kortInfo = await _personalKortService.GetKortInfoForUser(user.Email);

            if (kortInfo == null)
            {
                return BadRequest("There is no personalKort for your user.");
            }

            return Ok(kortInfo);
        }
    }
}
