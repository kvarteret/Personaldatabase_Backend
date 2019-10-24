using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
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
    [Route("api/[controller]")]
    public class HistorieController : DatabaseController
    {
        private readonly DbSet<Historie> _dbSet;

        public HistorieController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.historie;
        }

        [HttpPost("")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] HistorieAddModel model)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(model.id_gruppe)) return Forbidden();

            var entity = model.ToEntity();

            if (IsValid(entity))
            {
                // Add entity and check for failure
                _dbSet.Add(entity);
                var result = _context.SaveChanges();
                if (result == 0) return BadRequest(UnknownError);

                return Ok(entity.id);
            }

            return BadRequest();
        }

        [HttpPost("")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddAll([FromBody] List<HistorieAddModel> model)
        {
            List<int> ids = new List<int>();
            foreach (HistorieAddModel item in model)
            {
                // Check if user (gruppeadmin) is authorised
                if (!await GroupAdminIsAuthorized(item.id_gruppe)) continue;

                var entity = item.ToEntity();

                if (IsValid(entity))
                {
                    // Add entity and check for failure
                    _dbSet.Add(entity);
                    var result = _context.SaveChanges();
                    if (result != 0)
                    {
                        ids.Add(entity.id);
                    }
                }
            }
            return Ok(ids);
        }

        [HttpPost("")]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] HistorieUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Update the entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            _dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Historie Get(int id)
        {
            return _dbSet.Find(id);
        }

        //Usikker på om denne i det hele tatt blir brukt.
        [HttpGet("personal/{personalId:int}")]
        [Authorize]
        public List<Historie> GetAll(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId)).OrderByDescending(x => x.semester).ToList();
        }

        [HttpGet("getallforpersonal/{personalId:int}")]
        [Authorize]
        public List<HistorieListItemForPersonal> GetAllForPersonal(int personalId)
        {
            return GetAll(personalId).Select(x => GetForPersonModel(x)).ToList();
        }

        private HistorieListItemForPersonal GetForPersonModel(Historie historie)
        {
            Grupper gruppe = _context.grupper.Find(historie.id_gruppe);
            if (historie.id_verv != null)
            {
                Verv verv = _context.verv.Find(historie.id_verv);
                int pingvinpoeng = 0;
                if (historie.signert_kontrakt)
                {
                    pingvinpoeng = verv.pingvinpoeng;
                }
                return new HistorieListItemForPersonal(historie.id, gruppe.id, gruppe.navn, verv.id, verv.verv,
                    pingvinpoeng, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
            }
            return new HistorieListItemForPersonal(historie.id, gruppe.id, gruppe.navn, null, null,
                0, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
        }

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public List<HistorieListItemForGruppe> GetAllForGruppe(int gruppeId)
        {
            var resultList = _dbSet.Where(entity => entity.id_gruppe == gruppeId)
            .OrderByDescending(x => x.semester)
            .ThenByDescending(x => _context.verv.Where(y => y.id == x.id_verv).FirstOrDefault().pingvinpoeng)
            .ThenByDescending(x => x.id_verv)
            .ToList();

            return resultList.Select(x => GetForGruppeModel(x)).ToList();
        }

        private HistorieListItemForGruppe GetForGruppeModel(Historie historie)
        {
            Personal personal = _context.personal.Find(historie.id_personal);
            int? vervId = null;
            string vervName = null;
            if (historie.id_verv != null)
            {
                Verv verv = _context.verv.Find(historie.id_verv.Value);
                vervId = verv.id;
                vervName = verv.verv;
            }
            List<Personal_Kort> internkort = _context.personal_kort.Where(entity => entity.id_personal == personal.id).ToList();
            return new HistorieListItemForGruppe(historie.id, personal.id, personal.GetFullName(), vervId, vervName, personal.telefon, internkort, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
        }


        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = Get(id);

            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        private bool IsValid(Historie historie)
        {
            Console.WriteLine("Semester valid: " + SemesterUtils.IsValidSemester(historie.semester));
            if (SemesterUtils.IsValidSemester(historie.semester))
            {
                if (!_dbSet.Where(x => x.id_personal == historie.id_personal && x.id_gruppe == historie.id_gruppe && x.semester == historie.semester).Any())
                {
                    return true;
                }
            }
            return false;
        }
    }
}