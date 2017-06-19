using System;
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class HistorieController : DatabaseController
    {
        private DbSet<Historie> _dbSet;
        private DebugController authorizor;

        public HistorieController(KvarteretDbContext context, IAuthorizationService authService, UserManager<User> userManager) : base(context)
        {
            this._dbSet = _context.Historie;
            authorizor = new DebugController(authService, userManager);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Add([FromBody] HistorieAddModel model)
        {
            if (authorizor.PingGroupAsGruppeadmin(model.id_gruppe).Result is OkResult)
            {
                var entity = model.ToEntity();
                if (IsValid(entity))
                {

                    // Add entity and check for failure
                    _dbSet.Add(entity);
                    var result = _context.SaveChanges();
                    if (result == 0) return BadRequest(UnknownError);

                    return Ok(entity.id);
                }
                return BadRequest("Ulovlig operasjon. Forsøkte du å legge til en eksisterende historikk eller et semester som ikke har begynt?");
            }
            else
            {
                return Forbidden();
            }
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult AddAll([FromBody] List<HistorieAddModel> model)
        {
            List<int> ids = new List<int>();
            foreach (HistorieAddModel item in model)
            {
                var entity = item.ToEntity();
                if (IsValid(entity))
                {
                    // Add entity and check for failure
                    _dbSet.Add(entity);
                    var result = _context.SaveChanges();
                    if (result == 0) return BadRequest(UnknownError);
                    ids.Add(entity.id);
                }
            }
            return Ok(ids);
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Update([FromBody] HistorieUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();
            if (IsValid(entity))
            {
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
            return BadRequest("Ulovlig operasjon. Forsøkte du å legge til en eksisterende historikk eller et semester som ikke har begynt?");
        }

        [HttpGet("{id:int}")]
        public Historie Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet("{personalId:int}")]
        public List<Historie> GetAll(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId)).OrderByDescending(x => x.semester).ToList();
        }

        [HttpGet("{personalId:int}")]
        public List<HistorieListItemForPersonal> GetAllForPersonal(int personalId)
        {
            return GetAll(personalId).Select(x => GetForPersonModel(x)).ToList();
        }

        private HistorieListItemForPersonal GetForPersonModel(Historie historie)
        {
            Grupper gruppe = _context.Grupper.Find(historie.id_gruppe);
            Verv verv = _context.Verv.Find(historie.id_verv);
            return new HistorieListItemForPersonal(gruppe.id, gruppe.navn, verv.id, verv.verv,
                verv.pingvinpoeng, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
        }

        [HttpGet("{gruppeId:int}")]
        public List<HistorieListItemForGruppe> GetAllForGruppe(int gruppeId)
        {
            List<Historie> result = _dbSet.Where(entity => entity.id_gruppe == gruppeId).OrderByDescending(x => x.semester).ThenBy(x => x.id_verv).ToList();
            return result.Select(x => GetForGruppeModel(x)).ToList();
        }

        private HistorieListItemForGruppe GetForGruppeModel(Historie historie)
        {
            Personal personal = _context.Personal.Find(historie.id_personal);
            Verv verv = _context.Verv.Find(historie.id_verv.Value);
            List<Personal_Kort> internkort = _context.Personal_Kort.Where(entity => entity.id_personal == personal.id).ToList();
            return new HistorieListItemForGruppe(historie.id, personal.id, personal.GetFullName(), verv.id, verv.verv, personal.telefon, internkort, SemesterUtils.GetSemesterString(historie.semester), historie.signert_kontrakt);
        }

        [HttpGet("{id:int}")]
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

        private bool IsValid(Historie historie)
        {
            if (SemesterUtils.IsValidSemester(historie.semester))
            {
                if (_dbSet.Where(x => x.id_personal == historie.id_personal && x.id_gruppe == historie.id_gruppe && x.semester == historie.semester).Count() == 0)
                {
                    return true;
                }
            }
            return false;
        }

    }
}