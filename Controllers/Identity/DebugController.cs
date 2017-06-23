using System;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class DebugController : KvarteretController
    {
        public IAuthorizationService _authService;
        public UserManager<User> _userManager;

        public DebugController(IAuthorizationService authService, UserManager<User> userManager)
        {
            this._authService = authService;
            this._userManager = userManager;
        }

        [HttpGet]
        public string Ping()
        {
            return DateTime.Now.ToString();
        }

        [HttpGet]
        [Authorize]
        public string PingAsTilskuer()
        {
            return DateTime.Now.ToString();
        }

        [HttpGet]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public string PingAsGruppeadmin()
        {
            return DateTime.Now.ToString();
        }

        [HttpGet("{groupId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> PingGroupAsGruppeadmin(int groupId)
        {
            Console.WriteLine("IS THIS FUCKING USER NULL ?????: " + (User.Identity.Name == null));
            Console.WriteLine("AUTHENTICATED: " + (User.Identity.IsAuthenticated));
            Console.WriteLine("CLAIMS: " + User.Claims.ToArray());

            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            System.Diagnostics.Debug.WriteLine("user: " + user.Id);

            var isAuthorized = await _authService.AuthorizeAsync(User, requirement: new GruppeadminRequirement(user.Id, groupId), resource: null);
            System.Diagnostics.Debug.WriteLine("isAuth: " + isAuthorized);

            if (!isAuthorized)
            {
                return StatusCode(403);
            }

            return Ok(DateTime.Now.ToString());
        }

        [HttpGet]
        [Authorize(Policy = AuthConstants.Admin)]
        public string PingAsAdmin()
        {
            return DateTime.Now.ToString();
        }

        [Authorize]
        [HttpGet]
        public object Claims()
        {
            return User.Claims.Select(c =>
            new
            {
                Type = c.Type,
                Value = c.Value
            });
        }
    }
}