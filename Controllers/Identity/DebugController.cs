using Microsoft.AspNetCore.Antiforgery;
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
    }
}