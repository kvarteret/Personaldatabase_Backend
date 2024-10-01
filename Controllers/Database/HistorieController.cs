#nullable enable
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class HistorieController : DatabaseController
    {
        private readonly DbSet<Historie> _dbSet;

        public HistorieController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            _dbSet = _context.historie;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] HistorieAddModel model)
        {
            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(model.id_gruppe)) return Forbidden();

            var entity = model.ToEntity();

            if (!IsValid(entity)) return BadRequest();
            
            // Add entity and check for failure
            _dbSet.Add(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);

        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddAll([FromBody] List<HistorieAddModel> model)
        {
            var ids = new List<int>();
            foreach (var item in model)
            {
                // Check if user (gruppeadmin) is authorised
                if (!await GroupAdminIsAuthorized(item.id_gruppe)) continue;

                var entity = item.ToEntity();

                if (!IsValid(entity)) continue;
                
                // Add entity and check for failure
                _dbSet.Add(entity);
                var result = await _context.SaveChangesAsync();
                if (result != 0)
                {
                    ids.Add(entity.id);
                }
            }
            return Ok(ids);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] HistorieUpdateModel model)
        {
            var entity = await _dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.id == model.id);
            
            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();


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
        public Task<Historie?> Get(int id) => _dbSet.FirstOrDefaultAsync(h => h.id == id);

        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<Historie>> GetAll(int personalId) =>
            _dbSet
                .Where(entity => entity.id_personal == personalId)
                .OrderByDescending(x => x.semester)
                .ToListAsync();

        [HttpGet("{personalId:int}")]
        [Authorize]
        [ResponseCache(Duration = 10)]
        public async Task<List<HistorieListItemForPersonal>> GetAllForPersonal(int personalId)
        {
            var historie = await GetAll(personalId);
            
            var vervIdsToFetchFromDatabase = historie
                .Where(h => h.id_verv != null)
                .Select(h => h.id_verv)
                .ToHashSet();
            var vervIdToVervInfo = await _context.verv
                .Where(v => vervIdsToFetchFromDatabase.Contains(v.id))
                .ToDictionaryAsync(verv => verv.id);
            
            var groupIdsToFetchFromDatabase = historie.Select(h => h.id_gruppe).ToHashSet();
            var groupIdToGroupInfo = await _context.grupper
                .Where(g => groupIdsToFetchFromDatabase.Contains(g.id))
                .ToDictionaryAsync(group => group.id);
            
            var output = new List<HistorieListItemForPersonal>();
            foreach (var historyEntity in historie)
            {
                var group = groupIdToGroupInfo[historyEntity.id_gruppe];
                Verv? verv = null;
                if (historyEntity.id_verv != null)
                {
                    vervIdToVervInfo.TryGetValue(historyEntity.id_verv.Value, out verv);
                }
                var pingvinPoeng = historyEntity.signert_kontrakt ? verv?.pingvinpoeng ?? 0 : 0;

                var readModel = new HistorieListItemForPersonal(
                    historyEntity.id,
                    group.id,
                    group.navn,
                    historyEntity.id_verv,
                    verv?.verv,
                    pingvinPoeng,
                    SemesterUtils.GetSemesterString(historyEntity.semester),
                    historyEntity.signert_kontrakt
                );
                output.Add(readModel);
            }
            return output;
        }

        /// <summary>
        /// "Kort" means a frontend "card" visualised in frontend.
        /// It is not a physical card. But `kort` property is a list of physical cards.
        /// </summary>
        private class PersonalGruppeKort
        {
            public Personal personal { get; set; }
            public Historie historie { get; set; }
            public IEnumerable<Personal_Kort> kort { get; set; }
        }

        [HttpGet("{gruppeId:int}")]
        [ResponseCache(Duration = 15)]
        public async Task<List<HistorieListItemForGruppe>> GetAllForGruppe(int gruppeId)
        {
            // Had to split this into two queries because of some EF action that was not translatable to SQL
            // It was probably the GroupJoin that caused the issue
            // Can probably be improved in future
            var personalHistorieQuery = await _dbSet
                .Where(entity => entity.id_gruppe == gruppeId)
                .Join(_context.personal,
                    x => x.id_personal,
                    x => x.id,
                    (historie, personal) => new { historie, personal })
                .ToListAsync();

            // Will run a second query to fetch personalKort for each personnel
            var resultList = personalHistorieQuery
                .GroupJoin(_context.personal_kort,
                    x => x.personal.id,
                    x => x.id_personal,
                    (x, kort) =>
                        new PersonalGruppeKort()
                        {
                            personal = x.personal,
                            historie = x.historie,
                            kort = kort,
                        })
                .OrderByDescending(x => x.historie.semester)
                // .ThenByDescending(x => _context.verv.FirstOrDefault(y => y.id == x.historie.id_verv).pingvinpoeng)
                .ThenByDescending(x => x.historie.id_verv)
                .ToList();

            var output = new List<HistorieListItemForGruppe>();

            var vervIdsToFetchFromDatabase = resultList
                .Where(h => h.historie.id_verv != null)
                .Select(h => h.historie.id_verv.Value)
                .ToHashSet();
            // Fetch all verv in one database operation instead of doing it one by one
            var vervIdToVervInformation = await _context.verv
                .Where(v => vervIdsToFetchFromDatabase.Contains(v.id))
                .ToDictionaryAsync(verv => verv.id);
                
            foreach (var p in resultList)
            {
                int? vervId = null;
                string? vervName = null;
                if (p.historie.id_verv != null)
                {
                    vervIdToVervInformation.TryGetValue(p.historie.id_verv.Value, out var verv);
                    vervId = verv?.id;
                    vervName = verv?.verv;
                }

                var readModel = new HistorieListItemForGruppe(
                    p.historie.id,
                    p.personal.id,
                    p.personal.GetFullName(),
                    vervId,
                    vervName,
                    p.personal.telefon,
                    p.kort.ToList(),
                    SemesterUtils.GetSemesterString(p.historie.semester),
                    p.historie.signert_kontrakt
                );
                
                output.Add(readModel);
            }
            
            return output;
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await Get(id);
            
            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Check if user (gruppeadmin) is authorised
            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        private bool IsValid(Historie historie)
        {
            Console.WriteLine("Semester valid: " + SemesterUtils.IsValidSemester(historie.semester));
            if (SemesterUtils.IsValidSemester(historie.semester))
            {
                return !_dbSet.Any(x =>
                    x.id_personal == historie.id_personal && x.id_gruppe == historie.id_gruppe &&
                    x.semester == historie.semester);
            }
            return false;
        }
    }
}