using KvarteretBackend.Controllers.Identity;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Controllers.Database
{
    public class DatabaseController : KvarteretController
    {
        protected readonly KvarteretDbContext _context;

        public DatabaseController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            this._context = context;
        }
    }
}