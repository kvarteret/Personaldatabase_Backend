using System;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KvarteretBackend.Controllers.Identity
{
    [Route("api/[controller]/[action]")]
    public class DebugController : Controller
    {
        private readonly IAntiforgery _antiforgery;

        public DebugController(IAntiforgery antiforgery)
        {
            _antiforgery = antiforgery;
        }

        [HttpGet]
        public IActionResult GetXsrfToken()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);

            return new ObjectResult(new
            {
                token = tokens.RequestToken,
                tokenName = tokens.HeaderName
            });
        }

        [HttpGet]
        public string Ping()
        {
            return DateTime.Now.ToString();
        }

        [Authorize]
        [HttpGet]
        public string PingWithAuthorize()
        {
            return DateTime.Now.ToString();
        }

        [ValidateAntiForgeryToken]
        [HttpGet]
        public string PingWithAntiforgeryToken()
        {
            return DateTime.Now.ToString();
        }
    }
}