using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.GenericModels;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalKortController : DatabaseController
    {

        public PersonalKortController(
            KvarteretDbContext context, 
            UserManager<User> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Get()
        {
            var claimsIdentity = this.User.Identity as ClaimsIdentity;
            var userId = claimsIdentity.FindFirst(ClaimTypes.Name)?.Value;
            var email = claimsIdentity.FindFirst(ClaimTypes.Email)?.Value;
            //User user = await _userManager.GetUserAsync(HttpContext.User);
            var personal = await _context.personal
                .Where(p => p.epost == email)
                .FirstOrDefaultAsync();

            if (personal == null) return BadRequest("There is no personalKort for you user.");

            var historie = await _context.historie
                .Where(h => h.id_personal == personal.id)
                .OrderByDescending(h => h.semester)
                .FirstOrDefaultAsync();

            var verv = await _context.verv
                .Where(v => v.id == historie.id_verv)
                .FirstOrDefaultAsync();

            var gruppenavn = await _context.grupper
                .Where(g => g.id == verv.id_gruppe)
                .Select(g => g.navn)
                .FirstOrDefaultAsync();

            var semestere = await _context.historie
                .Select(h => h.semester)
                .Distinct()
                .ToListAsync();

            var personalKortInfo = new PersonalKortInfo()
            {
                fornavn = personal.fornavn,
                etternavn = personal.etternavn,
                epost = personal.epost,
                fodselsdato = personal.fodselsdato,
                gruppenavn = gruppenavn,
                semestere = semestere,
                id = personal.id
            };

            return Ok(personalKortInfo);
        }

       
    }
}