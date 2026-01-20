#nullable enable
using KvarteretBackend.Authorization;
using KvarteretBackend.Application.Services.Historie;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Historie
{
    [Route("api/[controller]/[action]")]
    public class HistorieController : DatabaseController
    {
        private readonly IHistorieService _historieService;

        public HistorieController(
            IHistorieService historieService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _historieService = historieService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] HistorieAddModel model)
        {
            if (!await GroupAdminIsAuthorized(model.id_gruppe)) return Forbidden();

            var entity = model.ToEntity();
            var id = await _historieService.Add(entity);
            return Ok(id);

        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddAll([FromBody] List<HistorieAddModel> model)
        {
            var entities = new List<Db.Historie>();
            foreach (var item in model)
            {
                if (!await GroupAdminIsAuthorized(item.id_gruppe)) continue;

                entities.Add(item.ToEntity());
            }
            var ids = await _historieService.AddAll(entities);
            return Ok(ids);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] HistorieUpdateModel model)
        {
            var entity = await _historieService.Get(model.id);
            
            if (entity == null) return NotFound(EntityDoesNotExist);

            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            entity = model.UpdateEntityFromModel(entity);

            await _historieService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var entity = await _historieService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<Db.Historie>> GetAll(int personalId) =>
            _historieService.GetAllForPerson(personalId);

        [HttpGet("{personalId:int}")]
        [Authorize]
        [ResponseCache(Duration = 10)]
        public Task<List<Db.HistorieListItemForPersonal>> GetAllForPersonal(int personalId) =>
            _historieService.GetAllForPersonalView(personalId);

        [HttpGet("{gruppeId:int}")]
        [ResponseCache(Duration = 15)]
        public Task<List<Db.HistorieListItemForGruppe>> GetAllForGruppe(int gruppeId) =>
            _historieService.GetAllForGroupView(gruppeId);

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await _historieService.Get(id);
            
            if (entity == null) return NotFound(EntityDoesNotExist);

            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            await _historieService.Remove(entity);
            return Ok();
        }
    }
}
