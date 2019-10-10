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
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class DebugController : KvarteretController
    {
        public DebugController(
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory) { }
            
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
            if (await GroupAdminIsAuthorized(groupId))
            {
                return Ok(DateTime.Now.ToString());
            }
            else
            {
                return Forbidden();
            }
        }

        [HttpGet]
        [Authorize(Policy = AuthConstants.Admin)]
        public string PingAsAdmin()
        {
            return DateTime.Now.ToString();
        }

        [HttpGet]
        [Authorize]
        public object Claims()
        {
            return User.Claims.Select(c =>
            new
            {
                Type = c.Type,
                Value = c.Value
            });
        }

        [HttpGet]
        public object Crash()
        {
            throw new Exception("This is an unhandled exception.");
        }
    }
}