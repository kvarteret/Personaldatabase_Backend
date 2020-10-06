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
using LinqKit;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]")]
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
        [Route("Add")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Add([FromBody] PersonalAddModel model)
        {
            var entity = model.ToEntity();

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpPost]
        [Route("AddRegistrering")]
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

            foreach (Registrering r in nyeRegistreringer)
                await SendRegistreringMailAsync(r);

            return Ok("Brukere er lagt til");
        }

        private async Task SendRegistreringMailAsync(Registrering r)
        {
            string url = "https://personal.kvarteret.no/nyFrivillig/?token=" + r.token;
            string subject = "Link til Registrering av Frivillig";
            string body = $"Hei her er din registreringslink: {url} \n Gleder oss til � v�re med deg!";
            await _emailSender.SendEmailAsync(r.epost, subject, body);
        }

        [HttpPost]
        [Route("NyFrivillig")]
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
            int rows = await _context.SaveChangesAsync();

            _context.registrering.Remove(validToken[0]);
            return Ok(token);
        }

        [HttpGet]
        [Route("GetAllNyFrivillig")]
        //   [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<List<NyttPersonal>> GetAllNyFrivillig()
        {
            return await _context.nytt_personal.ToListAsync();
        }

        [HttpDelete("{id:int}")]
        [Route("SlettNyFrivillig")]
        //   [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> SlettNyFrivillig(int id)
        {
            NyttPersonal nyttPersonal = await (from f in _context.nytt_personal
                                               where f.id == id
                                               select f).FirstOrDefaultAsync();
            if (nyttPersonal == null)
                return BadRequest("Ny frivillig med id " + id + " ble ikke funnet.");

            _context.nytt_personal.Remove(nyttPersonal);

            int rows = await _context.SaveChangesAsync();
            if (rows == 0)
                return BadRequest();
            return Ok();
        }

        [HttpPost("{id:int}")]
        [Route("GodkjennNyFrivillig")]
        //   [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> GodkjennNyFrivillig(int id)
        {
            NyttPersonal nyttPersonal = await (from f in _context.nytt_personal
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

            int rows = await _context.SaveChangesAsync();
            if (rows == 0)
                return BadRequest();
            return Ok();

        }

        [HttpPost]
        [ValidateModel]
        [Route("Update")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Update([FromBody] PersonalUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Update entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            _dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Route("Get")]
        [Authorize]
        public Personal Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        [Route("GetAll")]
        [Authorize]
        public List<PersonalListItemModel> GetAll()
        {
            return _dbSet.Select(entity => new PersonalListItemModel(entity.id, entity.fornavn, entity.etternavn, entity.fodselsdato, entity.telefon))
                .OrderBy(x => x.opprettet).OrderByDescending(x => x.id).ToList();
        }


        [HttpGet]
        [Route("")]
        [Authorize]
        public async Task<IActionResult> GetFrivillige(
            //[FromQuery(Name = "")] Guid? Id,
            [FromQuery(Name = "fornavn")] string fornavn,
            [FromQuery(Name = "etternavn")] string etternavn,
            [FromQuery(Name = "epost")] string epost,
            [FromQuery(Name = "kjonn")] string kjonn,
            [FromQuery(Name = "fodselsdato")] DateTime? fodselsdato, //dunno
            [FromQuery(Name = "gateadresse")] string gateadresse,
            [FromQuery(Name = "postnummerid")] int postnummerid,
            [FromQuery(Name = "telefon")] int telefon
            ) 
        {
            // Starts a new predicate, which will be run in sql where
            var predicate = PredicateBuilder.New<Personal>();

            // If query params exists, add them to predicate
            //if (Id != null && Id != Guid.Empty) { predicate.And(h => h.Id == Id); }
            if (fornavn != null && fornavn != "") { predicate.And(h => h.fornavn.Contains(fornavn)); }
            if (etternavn != null && etternavn != "") { predicate.And(h => h.etternavn.Contains(etternavn)); }
            if (epost != null && epost != "") { predicate.And(h => h.epost.Contains(epost)); }
            if (fodselsdato != null && fodselsdato != "") { predicate.And(h => h.fodselsdato.Contains(fodselsdato)); } //dateTime eller int?
            if (gateadresse != null && gateadresse != "") { predicate.And(h => h.gateadresse.Contains(gateadresse)); }
            if (postnummerid != null && postnummerid != 0)  { predicate.And(h => h.postnummerid.Contains(postnummerid)); } //hva bruker man for int? Compare to?
            if (telefon != null && telefon != 0)  { predicate.And(h => h.telefon.Contains(telefon); } //CompareTo?
            //VIKTIG 
            predicate.And(h => true);


            //Ikke kommet så langt, OrderBy, Limit og OrderDirection får rød strek under seg?????
            var results = await _context.HardwareDevices
            .Where(predicate)
            .ProjectTo<Personal>()
            .OrderBy(((OrderBy != null && OrderBy != "") ? OrderBy : "Id") + " " + ((OrderDirection != null && OrderDirection != "") ? OrderDirection.ToUpper() : "ASC"))
            .Skip((Limit != null ? (int)Limit : 50) * (Page != null ? (int)Page : 0))
            .Take(Limit != null ? (int)Limit : 50)
            .ToListAsync();

            return Ok(results);
        }
        


        [HttpGet("{id:int}")]
        [Route("Remove")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Remove(int id)
        {
            var entity = Get(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Route("GetPingvinSum")]
        [Authorize]
        public int GetPingvinSum(int id)
        {
            var historie = _context.historie.Where(entity => (entity.id_personal == id)).ToList();
            int sum = 0;
            foreach (var record in historie)
            {
                if (record.signert_kontrakt)
                {
                    sum += _context.verv.Find(record.id_verv.Value).pingvinpoeng;
                }
            }
            return sum;
        }

        [HttpGet("{id:int}")]
        [Route("GetAllGrupper")]
        [Authorize]
        public List<HistorieListItemForPersonal> GetAllGrupper(int id)
        {
            var historie = _context.historie.Where(entity => (entity.id_personal == id)).OrderByDescending(x => x.semester).ToList();
            List<Historie> result = new List<Historie>();
            foreach (var record in historie)
            {
                if (!HasGroupInList(record.id_gruppe, result))
                {
                    result.Add(record);
                }
            }
            return result.Select(x => GetForPersonModel(x)).ToList();
        }

        private HistorieListItemForPersonal GetForPersonModel(Historie historie)
        {
            Grupper gruppe = _context.grupper.Find(historie.id_gruppe);
            if (historie.id_verv != null)
            {
                Verv verv = _context.verv.Find(historie.id_verv);
                return new HistorieListItemForPersonal(historie.id, gruppe.id, gruppe.navn, verv.id, verv.verv,
                verv.pingvinpoeng, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
            }
            return new HistorieListItemForPersonal(historie.id, gruppe.id, gruppe.navn, null, null,
                0, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
        }

        private bool HasGroupInList(int groupId, List<Historie> historie)
        {
            bool result = false;
            foreach (var record in historie)
            {
                if (record.id_gruppe == groupId)
                {
                    result = true;
                    break;
                }
            }
            return result;
        }

        [HttpPost]
        [Route("AddKort")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult AddKort([FromBody] PersonalKortAddModel model)
        {
            var entity = model.ToEntity();

            // Add entity and check for failure
            _context.personal_kort.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpGet("{id:int}")]
        [Route("GetKort")]
        [Authorize]
        public Personal_Kort GetKort(int id)
        {
            return _context.personal_kort.Find(id);
        }

        [HttpGet("{personalId:int}")]
        [Route("GetAllKort")]
        [Authorize]
        public List<Personal_Kort> GetAllKort(int personalId)
        {
            return _context.personal_kort.Where(entity => entity.id_personal == personalId).ToList();
        }

        [HttpGet("{kortId:int}")]
        [Route("RemoveKort")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult RemoveKort(int kortId)
        {
            var entity = GetKort(kortId);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _context.personal_kort.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }
    }
}