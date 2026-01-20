using KvarteretBackend.Application.DTOs.Personal;
using KvarteretBackend.Application.Services.Personal;
using KvarteretBackend.Authorization;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Personal
{
    /// <summary>
    /// Db.Personal endpoints for CRUD, history, and kort operations.
    /// </summary>
    [Route("api/[controller]/[action]")]
    public class PersonalController : DatabaseController
    {
        private readonly IPersonalService _personalService;
        private readonly IPersonalKortService _personalKortService;

        public PersonalController(
            IPersonalService personalService,
            IPersonalKortService personalKortService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _personalService = personalService;
            _personalKortService = personalKortService;
        }

        /// <summary>
        /// Creates a new person.
        /// </summary>
        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] PersonalAddModel model)
        {
            var request = new CreatePersonalRequest
            {
                FirstName = model.fornavn,
                LastName = model.etternavn,
                Email = model.epost ?? string.Empty,
                Gender = model.kjonn,
                Phone = model.telefon,
                BirthDate = ParseBirthDate(model.fodselsdato),
                StreetAddress = model.gateadresse,
                PostalCode = model.postnummerid
            };

            var id = await _personalService.CreatePerson(request);
            return Ok(id);
        }

        /// <summary>
        /// Updates an existing person.
        /// </summary>
        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] PersonalUpdateModel model)
        {
            var request = new UpdatePersonalRequest
            {
                Id = model.id,
                FirstName = model.fornavn,
                LastName = model.etternavn,
                Email = model.epost ?? string.Empty,
                Gender = model.kjonn,
                Phone = model.telefon,
                BirthDate = ParseBirthDate(model.fodselsdato),
                StreetAddress = model.gateadresse,
                PostalCode = model.postnummerid
            };

            await _personalService.UpdatePerson(request);
            return Ok();
        }

        /// <summary>
        /// Gets a person by id.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            var person = await _personalService.GetPerson(id);
            if (person == null)
            {
                return NotFound(EntityDoesNotExist);
            }

            return Ok(person);
        }

        /// <summary>
        /// Lists all people as list items.
        /// </summary>
        [HttpGet]
        [Authorize]
        public Task<List<PersonalListItemModel>> GetAll() => _personalService.GetAllListItems();

        /// <summary>
        /// Deletes a person by id.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            await _personalService.DeletePerson(id);
            return Ok();
        }

        /// <summary>
        /// Gets total pingvinpoeng for a person.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize]
        public Task<int> GetPingvinSum(int id) => _personalService.GetPingvinSum(id);

        /// <summary>
        /// Gets unique group history entries for a person.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize]
        public Task<List<Db.HistorieListItemForPersonal>> GetAllGrupper(int id) => _personalService.GetAllGrupper(id);

        /// <summary>
        /// Adds a kort to a person.
        /// </summary>
        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddKort([FromBody] PersonalKortAddModel model)
        {
            var id = await _personalKortService.CreateKort(model.id_personal, model.kortnummer);
            return Ok(id);
        }

        /// <summary>
        /// Gets a kort by id.
        /// </summary>
        [HttpGet("{id:int}")]
        [Authorize]
        public Task<Db.Personal_Kort?> GetKort(int id) => _personalKortService.GetKortById(id);

        /// <summary>
        /// Lists all kort for a person.
        /// </summary>
        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<Db.Personal_Kort>> GetAllKort(int personalId) => _personalKortService.GetAllKortForPerson(personalId);

        /// <summary>
        /// Deletes a kort by id.
        /// </summary>
        [HttpGet("{kortId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> RemoveKort(int kortId)
        {
            await _personalKortService.DeleteKort(kortId);
            return Ok();
        }

        private static DateTime? ParseBirthDate(string? rawDate)
        {
            if (string.IsNullOrWhiteSpace(rawDate))
            {
                return null;
            }

            if (DateTime.TryParse(rawDate, out var parsed))
            {
                return parsed;
            }

            throw new FormatException("Invalid birth date format.");
        }
    }
}
