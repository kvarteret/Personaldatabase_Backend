using KvarteretBackend.Authorization;
using KvarteretBackend.Application.Services.Paarorende;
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

namespace KvarteretBackend.Controllers.Paarorende
{
    [Route("api/[controller]/[action]")]
    public class PaarorendeController : DatabaseController
    {
        private readonly IPaarorendeService _paarorendeService;

        public PaarorendeController(
            IPaarorendeService paarorendeService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _paarorendeService = paarorendeService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] PaarorendeAddModel model)
        {
            var entity = model.ToEntity();

            var id = await _paarorendeService.Add(entity);
            return Ok(id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] PaarorendeUpdateModel model)
        {
            var entity = await _paarorendeService.Get(model.id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            entity = model.UpdateEntityFromModel(entity);

            await _paarorendeService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var entity = await _paarorendeService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<Db.Paarorende>> GetAll(int personalId) =>
            _paarorendeService.GetAllForPerson(personalId);

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var entity = await _paarorendeService.Get(id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            await _paarorendeService.Remove(entity);
            return Ok();
        }
    }
}
