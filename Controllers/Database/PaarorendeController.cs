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

namespace KvarteretBackend.Controllers.Database {
    [Route ("api/[controller]/[action]")]
    public class PaarorendeController : DatabaseController {
        private DbSet<Paarorende> dbSet;

        public PaarorendeController (KvarteretDbContext context) : base (context) {
            this.dbSet = _context.Paarorende;
        }

        [HttpPost]
        public IActionResult Add ([FromBody] string json) {
            var entity = JsonConvert.DeserializeObject<Paarorende> (json);
            dbSet.Add (entity);
            var result = _context.SaveChanges ();
            if (result == 0) return StatusCode (422, entity);
            return Ok ();
        }

        [HttpPost]
        public IActionResult Update ([FromBody] string json) {
            var entity = JsonConvert.DeserializeObject<Paarorende> (json);
            dbSet.Update (entity);
            var result = _context.SaveChanges ();
            if (result == 0) return StatusCode (422, entity);
            return Ok ();
        }

        [HttpGet ("{id:int}")]
        public Paarorende Get (int id) {
            return dbSet.Find (id);
        }

        [HttpGet ("{personalId:int}")]
        public List<Paarorende> GetAll (int personalId) {
            return dbSet.Where (entity => (entity.id_personal == personalId)).ToList ();
        }

        [HttpGet ("{id:int}")]
        public IActionResult Remove (int id) {
            var entity = Get (id);
            if (entity == null) return NotFound ();
            dbSet.Remove (entity);
            var result = _context.SaveChanges ();
            if (result == 0) return NotFound ();
            return Ok ();
        }
    }
}