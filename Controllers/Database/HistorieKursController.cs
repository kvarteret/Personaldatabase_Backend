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
    public class HistorieKursController : DatabaseController
    {
        private DbSet<Historie_Kurs> _dbSet;

        public HistorieKursController(KvarteretDbContext context) : base(context)
        {
            this._dbSet = _context.Historie_Kurs;
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Add([FromBody] HistorieKursAddModel model)
        {
            var entity = model.ToEntity();

            if (_dbSet.Where(x => x.id_personal == entity.id_personal
                && x.id_kurs == entity.id_kurs
                && x.gjennomfort_dato == entity.gjennomfort_dato).Count() == 0)
            {
                // Add entity and check for failure
                _dbSet.Add(entity);
                var result = _context.SaveChanges();
                if (result == 0) return BadRequest(UnknownError);

                return Ok(entity.id);
            }
            return BadRequest("Entity already exists");
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult AddAll([FromBody] List<HistorieKursAddModel> model)
        {
            List<int> ids = new List<int>();
            foreach (HistorieKursAddModel item in model)
            {
                if (_dbSet.Where(x => x.id_personal == item.id_personal
                    && x.id_kurs == item.id_kurs
                    && x.gjennomfort_dato == item.gjennomfort_dato).Count() == 0)
                {
                    var entity = item.ToEntity();
                    // Add entity and check for failure
                    _dbSet.Add(entity);
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        ids.Add(entity.id);
                    }
                }
            }
            return Ok(ids);
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Update([FromBody] HistorieKursUpdateModel model)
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
        public Historie_Kurs Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet("{personalId}")]
        public List<Historie_Kurs> GetAll(int personalId)
        {
            return _dbSet.Where(p => (p.id_personal == personalId)).ToList();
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
            if (result == 0) return NotFound();

            return Ok();
        }

        [HttpGet("{personalId}")]
        public List<HistorieKursListItemForPersonal> GetAllForPersonal(int personalId)
        {
            List<Historie_Kurs> result = _dbSet.Where(p => (p.id_personal == personalId)).OrderByDescending(x => x.gjennomfort_dato).ToList();
            return result.Select(x => GetListItemForPersonModel(x)).ToList();
        }

        [HttpGet("{kursId}")]
        public List<HistorieKursListItemForKurs> GetAllForKurs(int kursId)
        {
            List<Historie_Kurs> result = _dbSet.Where(p => (p.id_kurs == kursId)).OrderByDescending(x => x.gjennomfort_dato).ToList();
            return result.Select(x => GetListItemForKursModel(x)).ToList();
        }

        private HistorieKursListItemForKurs GetListItemForKursModel(Historie_Kurs historie)
        {
            return new HistorieKursListItemForKurs(historie.id, _context.Personal.Find(historie.id_personal).GetFullName(), historie.gjennomfort_dato);
        }

        private HistorieKursListItemForPersonal GetListItemForPersonModel(Historie_Kurs historie)
        {
            return new HistorieKursListItemForPersonal(historie.id, _context.Kurs.Find(historie.id_kurs).navn, historie.gjennomfort_dato);
        }
    }
}