using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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
            _dbSet = _context.grupper;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Add([FromBody] GrupperAddModel model)
        {
            var entity = model.ToEntity();

            // Check if the name is unique
            var exist = await _dbSet.AsNoTracking().AnyAsync(e => e.navn == entity.navn);

            if (exist) return Conflict("The name " + entity.navn + " is taken.");

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = await _context.SaveChangesAsync();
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

            var entity = await _dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.id == model.id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Check if name has changed
            var nameHasChanged = entity.navn != model.navn;

            if (nameHasChanged)
            {
                // Check if the name is unique
                var exist = await _dbSet.AsNoTracking().AnyAsync(e => e.navn == model.navn);

                if (exist) return Conflict("The name " + entity.navn + " is taken.");
            }

            // Update the entity based on the model
            entity = model.UpdateEntityFromModel(entity);

            // Update entity and check for failure
            _dbSet.Update(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public ValueTask<Grupper> Get(int id) => _dbSet.FindAsync(id);

        [HttpGet]
        [Authorize]
        public Task<List<Grupper>> GetAll() => _dbSet.OrderBy(x => x.navn).ToListAsync();

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await Get(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        //ADMINS
        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public Task<List<Grupper_Admin_Kobling>> GetAssociatedGruppeadmins(int gruppeId) =>
            _context.grupper_admin_kobling.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public Task<List<Verv>> GetAssociatedVerv(int gruppeId) =>
            _context.verv.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        [HttpGet("{userId:int}")]
        [Authorize]
        public async Task<List<GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId)
        {
            var groupIds = await _context.grupper_admin_kobling
                .Where(x => x.id_user == userId)
                .Select(x => x.id_gruppe)
                .ToListAsync();

            // Fetch groups in one query and skip any missing/null
            var groups = await _dbSet
                .Where(g => groupIds.Contains(g.id))
                .Select(g => new GrupperListItemForAssociatedGroups(g.id, g.navn))
                .ToListAsync();

            return groups;
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> AddGroupAdmin(int gruppeId, int userId)
        {
            var groupExist = await _dbSet.AsNoTracking().AnyAsync(e => e.id == gruppeId);
            if (!groupExist) return NotFound(EntityDoesNotExist + " No such group.");

            var userExist = await _userManager.FindByIdAsync(userId.ToString()) != null;
            if (!userExist) return NotFound(EntityDoesNotExist + " No such user.");

            var exist = await _context.grupper_admin_kobling.AsNoTracking().AnyAsync(e => e.id_gruppe == gruppeId && e.id_user == userId);

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);

            var entity = new Grupper_Admin_Kobling(userId, gruppeId);

            // Add connection and check for failure
            _context.grupper_admin_kobling.Add(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveGroupAdmin(int gruppeId, int userId)
        {
            var exist = await _context.grupper_admin_kobling.AsNoTracking().AnyAsync(e => e.id_gruppe == gruppeId && e.id_user == userId);

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            var entity = new Grupper_Admin_Kobling(userId, gruppeId);

            // Remove connection and check for failure
            _context.grupper_admin_kobling.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveGroupsFromAdmin(int userId)
        {
            var exist = await _context.grupper_admin_kobling.AsNoTracking().AnyAsync(e => e.id_user == userId);

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            // Remove connection and check for failure
            _context.grupper_admin_kobling.ToListAsync().Result.RemoveAll(e => e.id_user == userId);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        // KURS
        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public async Task<List<Kurs>> GetAssociatedKurs(int gruppeId)
        {
            var koblinger = await _context.grupper_kurs_kobling.Where(x => x.id_gruppe == gruppeId).ToListAsync();
            return koblinger.Select(x => _context.kurs.Find(x.id_kurs)).ToList();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> AddGroupKurs(int gruppeId, int kursId)
        {
            var exist = await _context.grupper_kurs_kobling.AsNoTracking().AnyAsync(e => e.id_gruppe == gruppeId && e.id_kurs == kursId);

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);

            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);

            // Add connection and check for failure
            _context.grupper_kurs_kobling.Add(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveGroupKurs(int gruppeId, int kursId)
        {
            var exist = await _context.grupper_kurs_kobling.AsNoTracking().AnyAsync(e => e.id_gruppe == gruppeId && e.id_kurs == kursId);

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);

            // Remove connection and check for failure
            _context.grupper_kurs_kobling.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }
    }
}