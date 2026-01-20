#nullable enable
using KvarteretBackend.Application.Services.Personal;
using KvarteretBackend.Authorization;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Personal
{
    /// <summary>
    /// Handles photo upload and retrieval for personnel.
    /// </summary>
    [Route("api/[controller]/[action]")]
    public class PersonalBildeController : DatabaseController
    {
        private readonly IBildeManagementService _bildeService;

        public PersonalBildeController(
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IBildeManagementService bildeService) : base(userManager, authService, loggerFactory)
        {
            _bildeService = bildeService;
        }

        /// <summary>
        /// Uploads a photo for a person.
        /// </summary>
        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            var image = HttpContext.Request.Form.Files.FirstOrDefault();
            await _bildeService.UploadPhoto(personalId, image);
            return Ok();
        }

        /// <summary>
        /// Gets a photo for a person.
        /// </summary>
        [HttpGet("{personalId:int}/{thumb:bool}")]
        [Authorize]
        public async Task<ActionResult<Image>> GetBilde(int personalId, bool thumb)
        {
            var image = await _bildeService.GetPhoto(personalId);

            if (image == null)
            {
                return NotFound(EntityDoesNotExist);
            }

            return Ok(image);
        }

        /// <summary>
        /// Deletes a photo for a person.
        /// </summary>
        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int personalId)
        {
            await _bildeService.RemovePhoto(personalId);
            return Ok();
        }
    }
}
