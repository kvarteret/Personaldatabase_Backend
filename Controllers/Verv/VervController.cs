using KvarteretBackend.Authorization;
using KvarteretBackend.Application.Services.Verv;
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

namespace KvarteretBackend.Controllers.Verv
{
    [Route("api/[controller]/[action]")]
    public class VervController : DatabaseController
    {
        private readonly IVervService _vervService;

        public VervController(
            IVervService vervService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _vervService = vervService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] VervAddModel model)
        {
            if (!await GroupAdminIsAuthorized(model.id_gruppe)) return Forbidden();

            var entity = model.ToEntity();

            var id = await _vervService.Add(entity);
            return Ok(id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] VervUpdateModel model)
        {
            var entity = await _vervService.Get(model.id);
            if (entity == null) return NotFound(EntityDoesNotExist);

            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            entity = model.UpdateEntityFromModel(entity);

            await _vervService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var entity = await _vervService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet]
        [Authorize]
        public Task<List<Db.Verv>> GetAll() => _vervService.GetAll();

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public Task<List<Db.Verv>> GetAllForGruppe(int gruppeId) =>
            _vervService.GetAllForGroup(gruppeId);

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await _vervService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);

            if (!await GroupAdminIsAuthorized(entity.id_gruppe)) return Forbidden();

            await _vervService.Remove(entity);
            return Ok();
        }
    }
}
