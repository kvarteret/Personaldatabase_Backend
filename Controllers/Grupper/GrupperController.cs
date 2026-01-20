using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using KvarteretBackend.Authorization;
using KvarteretBackend.Application.Services.Grupper;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Grupper
{
    [Route("api/[controller]/[action]")]
    public class GrupperController : DatabaseController
    {
        private readonly IGrupperService _grupperService;

        public GrupperController(
            IGrupperService grupperService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _grupperService = grupperService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Add([FromBody] GrupperAddModel model)
        {
            var entity = model.ToEntity();

            var exist = await _grupperService.NameExists(entity.navn);
            if (exist) return Conflict("The name " + entity.navn + " is taken.");

            var id = await _grupperService.Add(entity);
            return Ok(id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] GrupperUpdateModel model)
        {
            if (!await GroupAdminIsAuthorized(model.id)) return Forbidden();

            var entity = await _grupperService.Get(model.id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            var nameHasChanged = entity.navn != model.navn;

            if (nameHasChanged)
            {
                var exist = await _grupperService.NameExists(model.navn, excludeId: entity.id);

                if (exist) return Conflict("The name " + entity.navn + " is taken.");
            }

            entity = model.UpdateEntityFromModel(entity);

            await _grupperService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var entity = await _grupperService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet]
        [Authorize]
        public Task<List<Db.Grupper>> GetAll() => _grupperService.GetAll();

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await _grupperService.Get(id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            await _grupperService.Remove(entity);
            return Ok();
        }

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public Task<List<Db.Grupper_Admin_Kobling>> GetAssociatedGruppeadmins(int gruppeId) =>
            _grupperService.GetAssociatedGroupAdmins(gruppeId);

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public Task<List<Db.Verv>> GetAssociatedVerv(int gruppeId) =>
            _grupperService.GetAssociatedVerv(gruppeId);

        [HttpGet("{userId:int}")]
        [Authorize]
        public Task<List<Db.GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId) =>
            _grupperService.GetAssociatedGrupper(userId);

        [HttpGet("{gruppeId:int}/{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> AddGroupAdmin(int gruppeId, int userId)
        {
            var groupExist = await _grupperService.GroupExists(gruppeId);
            if (!groupExist) return NotFound(EntityDoesNotExist + " No such group.");

            var userExist = await _grupperService.UserExists(userId);
            if (!userExist) return NotFound(EntityDoesNotExist + " No such user.");

            var exist = await _grupperService.GroupAdminExists(gruppeId, userId);

            if (exist) return Conflict(EntityAlreadyExists);

            await _grupperService.AddGroupAdmin(gruppeId, userId);
            return Ok();
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveGroupAdmin(int gruppeId, int userId)
        {
            var exist = await _grupperService.GroupAdminExists(gruppeId, userId);

            if (!exist) return NotFound(EntityDoesNotExist);

            await _grupperService.RemoveGroupAdmin(gruppeId, userId);
            return Ok();
        }

        [HttpGet("{userId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveGroupsFromAdmin(int userId)
        {
            var exist = await _grupperService.AnyGroupAdminForUser(userId);

            if (!exist) return NotFound(EntityDoesNotExist);

            await _grupperService.RemoveGroupsFromAdmin(userId);
            return Ok();
        }

        [HttpGet("{gruppeId:int}")]
        [Authorize]
        public async Task<List<Db.Kurs>> GetAssociatedKurs(int gruppeId)
        {
            return await _grupperService.GetAssociatedKurs(gruppeId);
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> AddGroupKurs(int gruppeId, int kursId)
        {
            var exist = await _grupperService.GroupKursExists(gruppeId, kursId);

            if (exist) return Conflict(EntityAlreadyExists);

            await _grupperService.AddGroupKurs(gruppeId, kursId);
            return Ok();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> RemoveGroupKurs(int gruppeId, int kursId)
        {
            var exist = await _grupperService.GroupKursExists(gruppeId, kursId);

            if (!exist) return NotFound(EntityDoesNotExist);

            await _grupperService.RemoveGroupKurs(gruppeId, kursId);
            return Ok();
        }
    }
}
