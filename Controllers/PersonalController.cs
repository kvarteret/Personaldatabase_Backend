using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend;
using KvarteretBackend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class PersonalController : KvarteretController
    {
        private DbSet<Personal> dbSet;

        public PersonalController(KvarteretDBContext context) : base(context) { 
            this.dbSet = _context.Personal;
        }

        [HttpPost]
        public IActionResult Add([FromBody]string json)
        {
            Personal entity = JsonConvert.DeserializeObject<Personal>(json);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody]string json)
        {
            Personal entity = JsonConvert.DeserializeObject<Personal>(json);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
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
            return dbSet.Select(entity => new PersonalListItem(entity.id, entity.fullt_navn, entity.fodselsdato, entity.telefon)).ToList();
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