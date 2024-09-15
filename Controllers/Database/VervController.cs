using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class VervController : DatabaseController
    {
        private readonly DbSet<Verv> _dbSet;

        public VervController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this._dbSet = _context.verv;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] VervAddModel model)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(model.id_gruppe)) return Forbidden();

            var entity = model.ToEntity();

            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] VervUpdateModel model)
        {
            var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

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
        public Verv Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        [Authorize]
        public List<Verv> GetAll()
        {
            return _dbSet.ToList();
        }

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public async Task<List<Verv>> GetAllForGruppe(int gruppeId)
        {
            var verv = await _dbSet
                .Where(x => x.id_gruppe == gruppeId)
                .ToListAsync();
            if (verv.Any())
            {
                // Very inefficient to run db query for each verv just to get last semester it was used
                // I have not dared to try to improve this yet as it is not tested, but it should work
                var lastUsed = new Dictionary<int, int>();
                foreach (var v in verv)
                {
                    lastUsed[v.id] = await GetLastUsedSemester(v.id);
                }
                
                return verv
                    .OrderByDescending(v => lastUsed[v.id])
                    .ThenByDescending(x => x.pingvinpoeng)
                    .ToList();
            }
            return new List<Verv>();
        }

        private async Task<int> GetLastUsedSemester(int id)
        {
            var semesters = await _context.historie
                .Where(x => x.id_verv == id)
                .ToListAsync();
            if (semesters.Any())
            {
                return semesters
                    .OrderByDescending(x => x.semester)
                    .Select(x => x.semester)
                    .First();
            }
            return 0;
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = Get(id);

            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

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