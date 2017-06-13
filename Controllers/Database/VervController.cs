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
    public class VervController : DatabaseController
    {
        private DbSet<Verv> dbSet;

        public VervController(KvarteretDbContext context) : base(context) { 
            this.dbSet = _context.Verv;
        }

        [HttpPost]
        public IActionResult Add([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Verv>(json);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Verv>(json);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Verv Get(int id)
        {
            return dbSet.Find(id);
        }

        [HttpGet]
        public List<Verv> GetAll()
        {
            return dbSet.ToList();
        }

        [HttpGet("{gruppeId:int}")]
        public List<Verv> GetAllForGruppe(int gruppeId)
        {
            return dbSet.Where(x => x.id_gruppe == gruppeId).ToList();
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