using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalController : DatabaseController
    {
        private readonly DbSet<Personal> _dbSet;
        private readonly IEmailSender _emailSender;

        public PersonalController(
            IEmailSender emailSender,
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.personal;
            this._emailSender = emailSender;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Add([FromBody] PersonalAddModel model)
        {
            var entity = model.ToEntity();

            // Check if entity email already exists
            if (_dbSet.Any(x => x.epost == entity.epost))
                return Conflict("The email " + entity.epost + " already exists");

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [Obsolete("Was never used, and should be removed")]
        [HttpPost]
        public async Task<IActionResult> AddRegistrering([FromBody] string[] eposter)
        {
            // Verifisere epost?
            var nyeRegistreringer = eposter.Select(e => new Registrering
            {
                epost = e,
                token = Guid.NewGuid().ToString()
            }).ToList();
            _context.registrering.AddRange(nyeRegistreringer);
            await _context.SaveChangesAsync();

            foreach (var r in nyeRegistreringer)
                await SendRegistreringMailAsync(r);

            return Ok("Brukere er lagt til");
        }

        [Obsolete("Was never used, and should be removed")]
        private async Task SendRegistreringMailAsync(Registrering r)
        {
            var url = "https://personal.kvarteret.no/nyFrivillig/?token=" + r.token;
            var subject = "Link til Registrering av Frivillig";
            var body = $"Hei her er din registreringslink: {url} \n Gleder oss til � v�re med deg!";
            await _emailSender.SendEmailAsync(r.epost, subject, body);
        }

        [Obsolete("Was never used, and should be removed")]
        [HttpPost]
        public async Task<IActionResult> NyFrivillig([FromQuery(Name = "token")] string token, [FromBody] NyttPersonal personal)
        {
            // TODO: Add transaction for safety stuff
            var validToken = (from r in _context.registrering
                              where r.token == token
                              where r.epost == personal.epost
                              select r).ToList();
            if (validToken.Count == 0)
            {
                return BadRequest("Token is not valid");
            }
            _context.nytt_personal.Add(personal);
            var rows = await _context.SaveChangesAsync();

            _context.registrering.Remove(validToken[0]);
            return Ok(token);
        }

        [Obsolete("Was never used, and should be removed")]
        [HttpGet]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<List<NyttPersonal>> GetAllNyFrivillig()
        {
            return await _context.nytt_personal.ToListAsync();
        }

        [Obsolete("Was never used, and should be removed")]
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> SlettNyFrivillig(int id)
        {
            var nyttPersonal = await (from f in _context.nytt_personal
                                               where f.id == id
                                               select f).FirstOrDefaultAsync();
            if (nyttPersonal == null)
                return BadRequest("Ny frivillig med id " + id + " ble ikke funnet.");

            _context.nytt_personal.Remove(nyttPersonal);

            var rows = await _context.SaveChangesAsync();
            if (rows == 0)
                return BadRequest();
            return Ok();
        }

        [Obsolete("Was never used, and should be removed")]
        [HttpPost("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> GodkjennNyFrivillig(int id)
        {
            var nyttPersonal = await (from f in _context.nytt_personal
                                               where f.id == id
                                               select f).FirstOrDefaultAsync();
            if (nyttPersonal == null)
                return BadRequest("Ny frivillig med id " + id + " ble ikke funnet.");

            _context.personal.Add(new Personal()
            {
                epost = nyttPersonal.epost,
                fornavn = nyttPersonal.fornavn,
                etternavn = nyttPersonal.etternavn,
                telefon = nyttPersonal.telefon,
                kjonn = nyttPersonal.kjonn,
                gateadresse = nyttPersonal.gateadresse,
                postnummerid = nyttPersonal.postnummerid,
                fodselsdato = nyttPersonal.fodselsdato
            });

            _context.nytt_personal.Remove(nyttPersonal);

            var rows = await _context.SaveChangesAsync();
            if (rows == 0)
                return BadRequest();
            return Ok();

        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] PersonalUpdateModel model)
        {
            var entity = await _dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.id == model.id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Update entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            _dbSet.Update(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Personal Get(int id) => _dbSet.Find(id);

        [HttpGet]
        [Authorize]
        public Task<List<PersonalListItemModel>> GetAll() =>
            _dbSet
                .OrderByDescending(x => x.opprettet)
                .Select(entity =>
                    new PersonalListItemModel(entity.id, entity.fornavn, entity.etternavn, entity.fodselsdato,
                        entity.telefon))
                .ToListAsync();

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = Get(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove related rows that reference this personal record to avoid FK constraint violations
            var historieKurs = await _context.historie_kurs
                .Where(x => x.id_personal == id)
                .ToListAsync();
            if (historieKurs.Any())
            {
                _context.historie_kurs.RemoveRange(historieKurs);
            }

            var historie = await _context.historie
                .Where(x => x.id_personal == id)
                .ToListAsync();
            if (historie.Any())
            {
                _context.historie.RemoveRange(historie);
            }

            var personalKort = await _context.personal_kort
                .Where(x => x.id_personal == id)
                .ToListAsync();
            if (personalKort.Any())
            {
                _context.personal_kort.RemoveRange(personalKort);
            }

            var personalFil = await _context.personal_fil
                .Where(x => x.id_personal == id)
                .ToListAsync();
            if (personalFil.Any())
            {
                _context.personal_fil.RemoveRange(personalFil);
            }

            var personalBilde = await _context.personal_bilde
                .Where(x => x.id_personal == id)
                .ToListAsync();
            if (personalBilde.Any())
            {
                _context.personal_bilde.RemoveRange(personalBilde);
            }

            var paarorende = await _context.paarorende
                .Where(x => x.id_personal == id)
                .ToListAsync();
            if (paarorende.Any())
            {
                _context.paarorende.RemoveRange(paarorende);
            }

            // Persist deletions of dependent rows first
            await _context.SaveChangesAsync();

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Task<int> GetPingvinSum(int id) => 
            _context.historie
                .Where(entity => entity.id_personal == id && entity.signert_kontrakt)
                .SumAsync(e => e.verv.pingvinpoeng);

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<List<HistorieListItemForPersonal>> GetAllGrupper(int id)
        {
            var historie = await _context.historie
                .Where(entity => entity.id_personal == id)
                .OrderByDescending(x => x.semester)
                .ToListAsync();
            
            var result = new List<Historie>();
            foreach (var record in historie)
            {
                if (!HasGroupInList(record.id_gruppe, result))
                {
                    result.Add(record);
                }
            }
            return result.Select(GetForPersonModel).ToList();
        }

        private HistorieListItemForPersonal GetForPersonModel(Historie historie)
        {
            var gruppe = _context.grupper.Find(historie.id_gruppe);
            var verv = historie.id_verv != null ? _context.verv.Find(historie.id_verv) : null;

            return new HistorieListItemForPersonal(
                historie.id,
                gruppe.id,
                gruppe.navn,
                verv?.id,
                verv?.verv,
                0,
                SemesterUtils.GetSemesterString(historie.semester),
                historie.signert_kontrakt
            );
        }

        /// <summary>
        /// TODO: Improve and remove this unnecessary method
        /// </summary>
        private static bool HasGroupInList(int groupId, IEnumerable<Historie> historie) =>
            historie.Any(h => h.id_gruppe == groupId);

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddKort([FromBody] PersonalKortAddModel model)
        {
            var entity = model.ToEntity();

            // Add entity and check for failure
            _context.personal_kort.Add(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Personal_Kort GetKort(int id) =>
            _context.personal_kort.Find(id);

        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<Personal_Kort>> GetAllKort(int personalId) =>
            _context.personal_kort
                .Where(entity => entity.id_personal == personalId)
                .ToListAsync();

        [HttpGet("{kortId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> RemoveKort(int kortId)
        {
            var entity = GetKort(kortId);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _context.personal_kort.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }
    }
}