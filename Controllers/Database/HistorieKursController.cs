using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class HistorieKursController : DatabaseController
    {
        private readonly DbSet<Historie_Kurs> _dbSet;

        public HistorieKursController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.historie_kurs;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Add([FromBody] HistorieKursAddModel model)
        {
            var entity = model.ToEntity();

            // Check if entity exists
            if (!_dbSet.Where(x => x.id_personal == entity.id_personal
                && x.id_kurs == entity.id_kurs
                && x.gjennomfort_dato == entity.gjennomfort_dato).Any())
            {
                // Add entity and check for failure
                _dbSet.Add(entity);
                var result = _context.SaveChanges();
                if (result == 0) return BadRequest(UnknownError);

                return Ok(entity.id);
            }
            else
            {
                return Conflict(EntityAlreadyExists);
            }
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult AddAll([FromBody] List<HistorieKursAddModel> model)
        {
            List<int> ids = new List<int>();
            foreach (HistorieKursAddModel item in model)
            {
                var entity = item.ToEntity();

                // Check if entity exists
                if (!_dbSet.Where(x => x.id_personal == entity.id_personal
                    && x.id_kurs == entity.id_kurs
                    && x.gjennomfort_dato == entity.gjennomfort_dato).Any())
                {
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
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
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
        [Authorize]
        public Historie_Kurs Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet("{personalId}")]
        [Authorize]
        public List<Historie_Kurs> GetAll(int personalId)
        {
            return _dbSet.Where(p => (p.id_personal == personalId)).ToList();
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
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
        [Authorize]
        public List<HistorieKursListItemForPersonal> GetAllForPersonal(int personalId)
        {
            List<Historie_Kurs> result = _dbSet.Where(p => (p.id_personal == personalId)).OrderByDescending(x => x.gjennomfort_dato).ToList();
            return result.Select(x => GetListItemForPersonModel(x)).ToList();
        }

        [HttpGet("{kursId}")]
        [Authorize]
        public List<HistorieKursListItemForKurs> GetAllForKurs(int kursId)
        {
            List<Historie_Kurs> result = _dbSet.Where(p => (p.id_kurs == kursId)).OrderByDescending(x => x.gjennomfort_dato).ToList();
            return result.Select(x => GetListItemForKursModel(x)).ToList();
        }

        private HistorieKursListItemForKurs GetListItemForKursModel(Historie_Kurs historie)
        {
            var person = _context.personal.Find(historie.id_personal);
            return new HistorieKursListItemForKurs(historie.id, person.id, person.GetFullName(), historie.gjennomfort_dato);
        }

        private HistorieKursListItemForPersonal GetListItemForPersonModel(Historie_Kurs historie)
        {
            var kurs = _context.kurs.Find(historie.id_kurs);
            return new HistorieKursListItemForPersonal(historie.id, kurs.id, kurs.navn, historie.gjennomfort_dato);
        }
    }
}