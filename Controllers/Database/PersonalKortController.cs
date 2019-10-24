using System;
using KvarteretBackend.Data;
using KvarteretBackend.Models.GenericModels;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]")]
    public class PersonalKortController : DatabaseController
    {

        public PersonalKortController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
        }

        // api/personalkort
        [HttpGet("")]
        [Authorize(Policy = AuthConstants.Frivillig)]
        public async Task<IActionResult> Get()
        {
            var name = User.Identity.Name;
            var user = await _userManager.FindByNameAsync(User.Identity.Name);
            var email = user.Email;
            var personal = await _context.personal
                .Where(p => p.epost == email)
                .Include(p => p.historie)
                    .ThenInclude(h => h.gruppe)
                .Include(p => p.historie)
                    .ThenInclude(h => h.verv)
                .FirstOrDefaultAsync();

            if (personal == null) return BadRequest("There is no personalKort for you user.");

            var lastHistorie = personal.historie.OrderByDescending(h => h.semester).FirstOrDefault();
            var personalKortInfo = new PersonalKortInfo()
            {
                fornavn = personal.fornavn,
                etternavn = personal.etternavn,
                epost = personal.epost,
                fodselsdato = personal.fodselsdato,
                gruppenavn = lastHistorie?.gruppe.navn,
                semester = lastHistorie?.semester ?? 0,
                pingvinpoeng = personal.historie.Select(h => h.verv.pingvinpoeng).Sum(),
                id = personal.id
            };

            return Ok(personalKortInfo);
        }
        
        [HttpGet("motd")]
        [Authorize(Policy = AuthConstants.Frivillig)]
        public string GetMotd()
        {
            string[] art =
            {
                "bug",
                "mordi",
                "adelie", 
                "bøyle", 
                "dverg",
                "galápagos",
                "gulltop",
                "guløye",
                "horn",
                "humboldt",
                "hvitkinn",
                "kap",
                "keiser",
                "klippehopper",
                "konge",
                "langdusk",
                "magellan",
                "ring",
                "skog",
                "snares"
            };
            int seed = DateTime.Today.GetHashCode();
            int i = new Random(seed).Next(art.Length);
            return art[i] + "pingvin";
        }
    }
}