using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalController : DatabaseController
    {
        private readonly IPersonalService _personalService;

        public PersonalController(
            IPersonalService personalService,
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            _personalService = personalService;
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Add([FromBody] PersonalAddModel model)
        {
            var result = await _personalService.AddAsync(model);
            return ToActionResult(result);
        }

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Update([FromBody] PersonalUpdateModel model)
        {
            var result = await _personalService.UpdateAsync(model);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Task<Personal?> Get(int id) => _personalService.GetAsync(id);

        [HttpGet]
        [Authorize]
        public Task<List<PersonalListItemModel>> GetAll() => _personalService.GetAllAsync();

        [HttpGet("{id:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Remove(int id)
        {
            var result = await _personalService.RemoveAsync(id);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Task<int> GetPingvinSum(int id) => _personalService.GetPingvinSumAsync(id);

        [HttpGet("{id:int}")]
        [Authorize]
        public Task<List<HistorieListItemForPersonal>> GetAllGrupper(int id) => _personalService.GetAllGrupperAsync(id);

        [HttpPost]
        [ValidateModel]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> AddKort([FromBody] PersonalKortAddModel model)
        {
            var result = await _personalService.AddKortAsync(model);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public Task<Personal_Kort?> GetKort(int id) => _personalService.GetKortAsync(id);

        [HttpGet("{personalId:int}")]
        [Authorize]
        public Task<List<Personal_Kort>> GetAllKort(int personalId) => _personalService.GetAllKortAsync(personalId);

        [HttpGet("{kortId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> RemoveKort(int kortId)
        {
            var result = await _personalService.RemoveKortAsync(kortId);
            return ToActionResult(result);
        }

        private IActionResult ToActionResult(ServiceResult result)
        {
            return result.Result switch
            {
                ServiceResultType.Ok => Ok(),
                ServiceResultType.NotFound => NotFound(result.Error ?? EntityDoesNotExist),
                ServiceResultType.Conflict => Conflict(result.Error ?? EntityAlreadyExists),
                ServiceResultType.Forbidden => result.Error == null ? Forbidden() : Forbidden(result.Error),
                _ => BadRequest(result.Error ?? UnknownError)
            };
        }

        private IActionResult ToActionResult<T>(ServiceResult<T> result)
        {
            return result.Result switch
            {
                ServiceResultType.Ok => Ok(result.Value),
                ServiceResultType.NotFound => NotFound(result.Error ?? EntityDoesNotExist),
                ServiceResultType.Conflict => Conflict(result.Error ?? EntityAlreadyExists),
                ServiceResultType.Forbidden => result.Error == null ? Forbidden() : Forbidden(result.Error),
                _ => BadRequest(result.Error ?? UnknownError)
            };
        }
    }
}
