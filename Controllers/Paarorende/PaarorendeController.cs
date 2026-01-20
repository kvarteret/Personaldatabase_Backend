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
        public IActionResult Add([FromBody] PaarorendeAddModel model)
        {
            var entity = model.ToEntity();

            var id = _paarorendeService.Add(entity);
            return Ok(id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Update([FromBody] PaarorendeUpdateModel model)
        {
            var entity = _paarorendeService.Get(model.id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            entity = model.UpdateEntityFromModel(entity);

            _paarorendeService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public IActionResult Get(int id)
        {
            var entity = _paarorendeService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet("{personalId:int}")]
        [Authorize]
        public List<Db.Paarorende> GetAll(int personalId) =>
            _paarorendeService.GetAllForPerson(personalId);

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Remove(int id)
        {
            var entity = _paarorendeService.Get(id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            _paarorendeService.Remove(entity);
            return Ok();
        }
    }
}
