using System;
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
    public class HistorieController : DatabaseController
    {
        private DbSet<Historie> _dbSet;

        public HistorieController(KvarteretDbContext context) : base(context)
        {
            this._dbSet = _context.Historie;
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Add([FromBody] HistorieAddModel model)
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
        public IActionResult Update([FromBody] HistorieUpdateModel model)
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
        public Historie Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet("{personalId:int}")]
        public List<Historie> GetAll(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId)).ToList();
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
            if (result == 0) return BadRequest(UnknownError);
            
            return Ok();
        }
    }
}