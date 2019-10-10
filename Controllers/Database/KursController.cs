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
    public class KursController : DatabaseController
    {
        private readonly DbSet<Kurs> _dbSet;

        public KursController(
            KvarteretDbContext context, 
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.kurs;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult Add([FromBody] KursAddModel model)
        {
            var entity = model.ToEntity();

            // Check if the name is unique
            var exist = _dbSet.AsNoTracking().Where(e => (e.navn == entity.navn)).Any();

            if (exist) return Conflict("The name " + entity.navn + " is taken.");

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult Update([FromBody] KursUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Check if name has changed
            var nameHasChanged = entity.navn != model.navn;

            if (nameHasChanged)
            {
                // Check if the name is unique
                var exist = _dbSet.AsNoTracking().Where(e => (e.navn == model.navn)).Any();

                if (exist) return Conflict("The name " + entity.navn + " is taken.");
            }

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
        public Kurs Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        [Authorize]
        public List<Kurs> GetAll()
        {
            return _dbSet.ToList();
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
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
        [Authorize]
        public List<Grupper> GetAssociatedGrupper(int id)
        {
            List<Grupper_Kurs_Kobling> koblinger = _context.grupper_kurs_kobling.Where(x => x.id_kurs == id).ToList();
            return koblinger.Select(x => _context.grupper.Find(x.id_gruppe)).ToList();
        }
    }
}