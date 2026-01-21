using KvarteretBackend.Authorization;
using KvarteretBackend.Application.Services.Kurs;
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

namespace KvarteretBackend.Controllers.Kurs
{
    [Route("api/[controller]/[action]")]
    public class KursController : DatabaseController
    {
        private readonly IKursService _kursService;

        public KursController(
            IKursService kursService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _kursService = kursService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Add([FromBody] KursAddModel model)
        {
            var entity = model.ToEntity();

            var exist = await _kursService.NameExists(entity.navn);
            if (exist) return Conflict("The name " + entity.navn + " is taken.");

            var id = await _kursService.Add(entity);
            return Ok(id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Update([FromBody] KursUpdateModel model)
        {
            var entity = await _kursService.Get(model.id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            var nameHasChanged = entity!.navn != model.navn;

            if (nameHasChanged)
            {
                var exist = await _kursService.NameExists(model.navn, excludeId: entity.id);
                if (exist) return Conflict("The name " + entity.navn + " is taken.");
            }

            entity = model.UpdateEntityFromModel(entity);

            await _kursService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var entity = await _kursService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet]
        [Authorize]
        public Task<List<Db.Kurs>> GetAll() => _kursService.GetAll();

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await _kursService.Get(id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            await _kursService.Remove(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Task<List<Db.Grupper>> GetAssociatedGrupper(int id)
        {
            return _kursService.GetAssociatedGrupper(id);
        }
    }
}
