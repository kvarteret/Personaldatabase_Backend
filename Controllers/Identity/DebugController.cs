using System;
using KvarteretBackend.Constants;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class DebugController : Controller
    {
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

        
        [HttpGet]
        [Authorize(Policy = AuthConstants.Admin)]
        public string PingAsAdmin()
        {
            return DateTime.Now.ToString();
        }
    }
}