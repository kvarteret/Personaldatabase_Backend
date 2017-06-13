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
    public class GrupperController : DatabaseController
    {
        private DbSet<Grupper> _dbSet;

        public GrupperController(KvarteretDbContext context) : base(context)
        {
            this._dbSet = _context.Grupper;
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Add([FromBody] GrupperAddModel model)
        {
            var entity = model.ToEntity();

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Update([FromBody] GrupperUpdateModel model)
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
        public Grupper Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        public List<Grupper> GetAll()
        {
            return _dbSet.ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            var entity = Get(id);

            // Check if entity exists
            if (entity == null) return NotFound();

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return NotFound();

            return Ok();
        }

        [HttpGet("{id:int}")]
        public List<Kurs> GetAssociatedKurs(int id)
        {
            List<Grupper_Kurs_Kobling> koblinger = _context.Grupper_Kurs_Kobling.Where(x => x.id_gruppe == id).ToList();
            return koblinger.Select(x => _context.Kurs.Find(x.id_kurs)).ToList();
        }

        [HttpGet("{gruppeId:int}")]
        public List<Verv> GetAssociatedVerv(int gruppeId)
        {
            return _context.Verv.Where(x => x.id_gruppe == gruppeId).ToList();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        public IActionResult AddConnection(int gruppeId, int kursId)
        {
            var exist = _context.Grupper_Kurs_Kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_kurs == kursId)).Any();

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);
            
            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);

            // Add connection and check for failure
            _context.Grupper_Kurs_Kobling.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        public IActionResult RemoveConnection(int gruppeId, int kursId)
        {
            var exist = _context.Grupper_Kurs_Kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_kurs == kursId)).Any();

            // Check if connection exist
            if (!exist) return NotFound();

            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);
            
            // Remove connection and check for failure
            _context.Grupper_Kurs_Kobling.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return NotFound();

            return Ok();
        }
    }
}