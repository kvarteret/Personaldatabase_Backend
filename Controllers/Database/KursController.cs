using System.Collections.Generic;
using System.Linq;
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
    public class KursController : DatabaseController
    {
        private DbSet<Kurs> _dbSet;

        public KursController(KvarteretDbContext context) : base(context)
        {
            this._dbSet = _context.Kurs;
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Add([FromBody] KursAddModel model)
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
        public IActionResult Update([FromBody] KursUpdateModel model)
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
        public Kurs Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        public List<Kurs> GetAll()
        {
            return _dbSet.ToList();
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

        [HttpGet("{id:int}")]
        public List<Grupper> GetAssociatedGrupper(int id)
        {
            List<Grupper_Kurs_Kobling> koblinger = _context.Grupper_Kurs_Kobling.Where(x => x.id_kurs == id).ToList();
            return koblinger.Select(x => _context.Grupper.Find(x.id_gruppe)).ToList();
        }
    }
}