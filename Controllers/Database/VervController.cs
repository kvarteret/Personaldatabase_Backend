using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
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
        private DbSet<Verv> _dbSet;

        public VervController(KvarteretDbContext context) : base(context) { 
            this._dbSet = _context.Verv;
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Add([FromBody] VervAddModel model)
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
        public IActionResult Update([FromBody] VervUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Update entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            _dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        public Verv Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        public List<Verv> GetAll()
        {
            return _dbSet.ToList();
        }

        [HttpGet("{gruppeId:int}")]
        public List<Verv> GetAllForGruppe(int gruppeId)
        {
            var verv = _dbSet.Where(x => x.id_gruppe == gruppeId).ToList();
            if (verv.Any())
            {
                Dictionary<int, int> lastUsed = new Dictionary<int, int>();
                foreach (var item in verv)
                {
                    lastUsed.Add(item.id, GetLastUsedSemester(item.id));
                }
                return verv.OrderByDescending(v => lastUsed[v.id]).ToList();
            }
            return new List<Verv>();
        }

        private int GetLastUsedSemester(int id)
        {
           var semesters = _context.Historie.Where(x => x.id_verv == id).ToList();
           if (semesters.Any())
            {
                return semesters.OrderByDescending(x => x.semester).Select(x => x.semester).First();
            }
            return 0;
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
    }
}