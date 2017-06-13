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
    public class KursController : DatabaseController
    {
        private DbSet<Kurs> dbSet;

        public KursController(KvarteretDbContext context) : base(context)
        {
            this.dbSet = _context.Kurs;
        }

        [HttpPost]
        public IActionResult Add([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Kurs>(json);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Kurs>(json);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Kurs Get(int id)
        {
            return dbSet.Find(id);
        }

        [HttpGet]
        public List<Kurs> GetAll()
        {
            return dbSet.ToList();
        }

        [HttpGet("{id:int}")]
        public List<Grupper> GetAssociatedGrupper(int id)
        {
            List<Grupper_Kurs_Kobling> koblinger = _context.Grupper_Kurs_Kobling.Where(x => x.id_kurs == id).ToList();
            return koblinger.Select(x => _context.Grupper.Find(x.id_gruppe)).ToList();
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