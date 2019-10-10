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
        [Authorize]
        public async Task<IActionResult> Get()
        {
            var claimsIdentity = this.User.Identity as ClaimsIdentity;
            var userId = claimsIdentity.FindFirst(ClaimTypes.Name)?.Value;
            var email = claimsIdentity.FindFirst(ClaimTypes.Email)?.Value;
            //User user = await _userManager.GetUserAsync(HttpContext.User);
            var personal = await _context.personal
                .Where(p => p.epost == email)
                .Include(p => p.historie)
                    .ThenInclude(h => h.gruppe)
                .FirstOrDefaultAsync();

            if (personal == null) return BadRequest("There is no personalKort for you user.");

            /*
            var historie = await _context.historie
                .Where(h => h.id_personal == personal.id)
                .OrderByDescending(h => h.semester)
                .FirstOrDefaultAsync();

            var verv = await _context.verv
                .Where(v => v.id == historie.id_verv)
                .Include(v => v.gruppe)
                .FirstOrDefaultAsync();
            */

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
                gruppenavn = personal.historie.gruppe.navn,
                semestere = semestere,
                id = personal.id
            };

            return Ok(personalKortInfo);
        }

       
    }
}