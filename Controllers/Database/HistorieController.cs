using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class HistorieController : DatabaseController
    {
        private DbSet<Historie> dbSet;

        public HistorieController(KvarteretDbContext context) : base(context)
        {
            this.dbSet = _context.Historie;
        }

        [HttpPost]
        public IActionResult Add([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Historie>(json);

            
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Historie>(json);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Historie Get(int id)
        {
            return dbSet.Find(id);
        }

        [HttpGet("{personalId:int}")]
        public List<Historie> GetAll(int personalId)
        {
            return dbSet.Where(entity => (entity.id_personal == personalId)).OrderByDescending(x => x.semester).ToList();
        }

        [HttpGet("{personalId:int}")]
        public List<HistorieByPerson> GetAllForPerson(int personalId)
        {
            return GetAll(personalId).Select(x => GetByPersonModel(x)).ToList();
        }

        private HistorieByPerson GetByPersonModel(Historie historie)
        {
            string gruppenavn = _context.Grupper.Find(historie.id_gruppe).navn;
            Verv verv = _context.Verv.Find(historie.id_verv);
            return new HistorieByPerson(gruppenavn, verv.verv, verv.pingvinpoeng, historie.semester, historie.signert_kontrakt);
        }

        [HttpGet("{gruppeId:int}")]
        public List<HistorieByPerson> GetAllForGruppe(int gruppeId)
        {
            List<Historie> result = dbSet.Where(entity => entity.id_gruppe == gruppeId).OrderByDescending(x => x.semester).ToList();
            return result.Select(x => GetByPersonModel(x)).ToList();
        }

        private HistorieByGruppe GetByGruppeModel(Historie historie)
        {
            Personal personal = _context.Personal.Find(historie.id_personal);
            string verv = _context.Verv.Find(historie.id_verv).verv;
            List<Personal_Kort> internkort = _context.Personal_Kort.Where(entity => entity.id_personal == personal.id).ToList();
            return new HistorieByGruppe(personal.GetFullName(), verv, personal.telefon, internkort, historie.semester, historie.signert_kontrakt);
        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            var entity = Get(id);
            if (entity == null) return NotFound();
            dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return NotFound();
            return Ok();
        }
    }
}