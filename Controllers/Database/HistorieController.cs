using System;
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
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
    public class HistorieController : DatabaseController
    {
        private DbSet<Historie> _dbSet;

        public HistorieController(
            KvarteretDbContext context, 
            UserManager<User> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.Historie;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Add([FromBody] HistorieAddModel model)
        {
            var entity = model.ToEntity();

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Update([FromBody] HistorieUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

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

        [HttpGet("{personalId:int}")]
        [Authorize]
        public List<Historie> GetAll(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId)).OrderByDescending(x => x.semester).ToList();
        }

        [HttpGet("{personalId:int}")]
        [Authorize]
        public List<HistorieListItemForPersonal> GetAllForPersonal(int personalId)
        {
            return GetAll(personalId).Select(x => GetForPersonModel(x)).ToList();
        }

        private HistorieListItemForPersonal GetForPersonModel(Historie historie)
        {
            string gruppenavn = _context.Grupper.Find(historie.id_gruppe).navn;
            Verv verv = _context.Verv.Find(historie.id_verv);
            return new HistorieListItemForPersonal(gruppenavn, verv.verv, verv.pingvinpoeng, historie.semester, historie.signert_kontrakt);
        }

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public List<HistorieListItemForGruppe> GetAllForGruppe(int gruppeId)
        {
            List<Historie> result = _dbSet.Where(entity => entity.id_gruppe == gruppeId).OrderByDescending(x => x.semester).ToList();
            List<Verv> verv = _context.Verv.Where(x => x.id_gruppe == gruppeId).ToList();
            return result.Select(x => GetForGruppeModel(x, verv)).ToList();
        }

        private HistorieListItemForGruppe GetForGruppeModel(Historie historie, List<Verv> verv)
        {
            Personal personal = _context.Personal.Find(historie.id_personal);
            string vervnavn = verv.Where(x => x.id == historie.id_verv).First().verv;
            List<Personal_Kort> internkort = _context.Personal_Kort.Where(entity => entity.id_personal == personal.id).ToList();
            return new HistorieListItemForGruppe(personal.GetFullName(), vervnavn, personal.telefon, internkort, historie.semester, historie.signert_kontrakt);
        }

        [HttpGet("{id:int}")]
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

    }
}