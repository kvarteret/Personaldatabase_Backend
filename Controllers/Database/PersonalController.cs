using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalController : DatabaseController
    {
        private DbSet<Personal> dbSet;

        public PersonalController(KvarteretDbContext context) : base(context)
        {
            this.dbSet = _context.Personal;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Personal>(json);

            // Check if username is taken
            if (dbSet.AsNoTracking().Where(e => e.id == entity.id).Any()) return Conflict(EntityAlreadyExists);

            // Add entity and check for failure
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(entity);

            return Ok(entity.id);
        }

        [HttpPost]
        public IActionResult Update([FromBody] string json)
        {
            var model = JsonConvert.DeserializeObject<PersonalUpdateModel>(json);

            var entity = dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            Console.WriteLine(JsonConvert.SerializeObject(entity));
            entity = model.UpdateEntityFromModel(entity);
            Console.WriteLine(JsonConvert.SerializeObject(entity));

            // Update entity and check for failure
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(entity);

            return Ok();
        }

        [HttpGet("{id:int}")]
        public Personal Get(int id)
        {
            return dbSet.Find(id);
        }

        [HttpGet]
        public List<PersonalListItem> GetAll()
        {
            return dbSet.Select(entity => new PersonalListItem(entity.id, entity.fornavn, entity.etternavn, entity.fodselsdato, entity.telefon)).ToList();
        }

        [HttpGet("{id:int}")]
        public int GetPingvinSum(int id)
        {
            var historie = _context.Historie.Where(entity => (entity.id_personal == id)).ToList();
            int sum = 0;
            foreach (var record in historie) sum += _context.Verv.Find(record.id_verv.Value).pingvinpoeng;
            return sum;
        }

        [HttpGet("{id:int}")]
        public List<Historie> GetAllGroups(int id)
        {
            var historie = _context.Historie.Where(entity => (entity.id_personal == id)).OrderByDescending(x => x.semester).ToList();
            List<Historie> result = new List<Historie>();
            foreach (var record in historie)
            {
                if (!HasGroupInList(record.id_gruppe, result))
                {
                    result.Add(record);
                }
            }
            return result;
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

        [HttpPost]
        public IActionResult AddKort([FromBody] string json)
        {
            DbSet<Personal_Kort> dbSet = _context.Personal_Kort;
            var entity = JsonConvert.DeserializeObject<Personal_Kort>(json);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Personal_Kort GetKort(int id)
        {
            DbSet<Personal_Kort> dbSet = _context.Personal_Kort;
            return dbSet.Find(id);
        }

        [HttpGet("{personalId:int}")]
        public List<Personal_Kort> GetAllKort(int personalId)
        {
            DbSet<Personal_Kort> dbSet = _context.Personal_Kort;
            return dbSet.Where(entity => entity.id_personal == personalId).ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult RemoveKort(int id)
        {
            DbSet<Personal_Kort> dbSet = _context.Personal_Kort;
            var entity = GetKort(id);
            if (entity == null) return NotFound();
            dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return NotFound();
            return Ok();
        }
    }
}