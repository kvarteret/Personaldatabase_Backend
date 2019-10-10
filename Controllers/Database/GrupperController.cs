using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
using KvarteretBackend.Controllers.Identity;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class GrupperController : DatabaseController
    {
        private readonly DbSet<Grupper> _dbSet;

        public GrupperController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.grupper;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult Add([FromBody] GrupperAddModel model)
        {
            var entity = model.ToEntity();

            // Check if the name is unique
            var exist = _dbSet.AsNoTracking().Where(e => (e.navn == entity.navn)).Any();

            if (exist) return Conflict("The name " + entity.navn + " is taken.");

            // Add entity and check for failure
            var addRes = _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] GrupperUpdateModel model)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(model.id)) return Forbidden();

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

            // Update the entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            _dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Grupper Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        [Authorize]
        public List<Grupper> GetAll()
        {
            return _dbSet.OrderBy(x => x.navn).ToList();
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

        //ADMINS
        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public List<Grupper_Admin_Kobling> GetAssociatedGruppeadmins(int gruppeId)
        {
            return _context.grupper_admin_kobling.Where(x => x.id_gruppe == gruppeId).ToList();
        }

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public List<Verv> GetAssociatedVerv(int gruppeId)
        {
            return _context.verv.Where(x => x.id_gruppe == gruppeId).ToList();
        }

        [HttpGet("{userId:int}")]
        [Authorize]
        public List<GrupperListItemForAssociatedGroups> GetAssociatedGrupper(int userId)
        {
            var connections = _context.grupper_admin_kobling.Where(x => x.id_user == userId).ToList();
            var groups = new List<GrupperListItemForAssociatedGroups>();
            foreach (var connection in connections)
            {
                var group = Get(connection.id_gruppe);
                groups.Add(new GrupperListItemForAssociatedGroups(group.id, group.navn));
            }
            return groups;
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> AddGroupAdmin(int gruppeId, int userId)
        {
            var groupExist = _dbSet.AsNoTracking().Where(e => e.id == gruppeId).Any();
            if (!groupExist) return NotFound(EntityDoesNotExist + " No such group.");

            var userExist = await _userManager.FindByIdAsync(userId.ToString()) != null;
            if (!userExist) return NotFound(EntityDoesNotExist + " No such user.");

            var exist = _context.grupper_admin_kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_user == userId)).Any();

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);

            var entity = new Grupper_Admin_Kobling(userId, gruppeId);

            // Add connection and check for failure
            _context.grupper_admin_kobling.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult RemoveGroupAdmin(int gruppeId, int userId)
        {
            var exist = _context.grupper_admin_kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_user == userId)).Any();

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            var entity = new Grupper_Admin_Kobling(userId, gruppeId);

            // Remove connection and check for failure
            _context.grupper_admin_kobling.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult RemoveGroupsFromAdmin(int userId)
        {
            var exist = _context.grupper_admin_kobling.AsNoTracking().Where(e => (e.id_user == userId)).Any();

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            // Remove connection and check for failure
            _context.grupper_admin_kobling.ToList().RemoveAll(e => (e.id_user == userId));
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        // KURS
        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public List<Kurs> GetAssociatedKurs(int gruppeId)
        {
            List<Grupper_Kurs_Kobling> koblinger = _context.grupper_kurs_kobling.Where(x => x.id_gruppe == gruppeId).ToList();
            return koblinger.Select(x => _context.kurs.Find(x.id_kurs)).ToList();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult AddGroupKurs(int gruppeId, int kursId)
        {
            var exist = _context.grupper_kurs_kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_kurs == kursId)).Any();

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);

            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);

            // Add connection and check for failure
            _context.grupper_kurs_kobling.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult RemoveGroupKurs(int gruppeId, int kursId)
        {
            var exist = _context.grupper_kurs_kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_kurs == kursId)).Any();

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);

            // Remove connection and check for failure
            _context.grupper_kurs_kobling.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }
    }
}