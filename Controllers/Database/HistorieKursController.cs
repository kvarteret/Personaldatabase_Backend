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
    public class HistorieKursController : DatabaseController
    {
        private DbSet<Historie_Kurs> dbSet;

        public HistorieKursController(KvarteretDbContext context) : base(context)
        {
            this.dbSet = _context.Historie_Kurs;
        }

        [HttpPost]
        public IActionResult Add([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Historie_Kurs>(json);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody] string json)
        {
            var entity = JsonConvert.DeserializeObject<Historie_Kurs>(json);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Historie_Kurs Get(int id)
        {
            return dbSet.Find(id);
        }

        [HttpGet("{personalId}")]
        public List<Historie_Kurs> GetAll(int personalId)
        {
            return dbSet.Where(p => (p.id_personal == personalId)).ToList();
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