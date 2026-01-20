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
using System.Linq;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Historie
{
    [Route("api/[controller]/[action]")]
    public class HistorieKursController : DatabaseController
    {
        private readonly IHistorieKursService _historieKursService;

        public HistorieKursController(
            IHistorieKursService historieKursService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _historieKursService = historieKursService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Add([FromBody] HistorieKursAddModel model)
        {
            var entity = model.ToEntity();
            var id = _historieKursService.Add(entity);
            return Ok(id);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult AddAll([FromBody] List<HistorieKursAddModel> model)
        {
            var entities = model.Select(item => item.ToEntity()).ToList();
            var ids = _historieKursService.AddAll(entities);
            return Ok(ids);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Update([FromBody] HistorieKursUpdateModel model)
        {
            var entity = _historieKursService.Get(model.id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            entity = model.UpdateEntityFromModel(entity);

            _historieKursService.Update(entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public IActionResult Get(int id)
        {
            var entity = _historieKursService.Get(id);
            if (entity == null) return NotFound(EntityDoesNotExist);
            return Ok(entity);
        }

        [HttpGet("{personalId}")]
        [Authorize]
        public List<Db.Historie_Kurs> GetAll(int personalId) =>
            _historieKursService.GetAllForPerson(personalId);

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult Remove(int id)
        {
            var entity = _historieKursService.Get(id);

            if (entity == null) return NotFound(EntityDoesNotExist);

            _historieKursService.Remove(entity);

            return Ok();
        }

        [HttpGet("{personalId}")]
        [Authorize]
        public List<Db.HistorieKursListItemForPersonal> GetAllForPersonal(int personalId) =>
            _historieKursService.GetAllForPersonalView(personalId);

        [HttpGet("{kursId}")]
        [Authorize]
        public List<Db.HistorieKursListItemForKurs> GetAllForKurs(int kursId) =>
            _historieKursService.GetAllForKursView(kursId);
    }
}
