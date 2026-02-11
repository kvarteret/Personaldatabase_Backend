#nullable enable
using KvarteretBackend.Application.Services.Search;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Models.Search;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class SearchController : KvarteretController
    {
        private readonly ISearchService _searchService;

        public SearchController(
            ISearchService searchService,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _searchService = searchService;
        }

        [HttpGet]
        [AllowAnonymous]
        public int GetCurrentSemester() => SemesterUtils.GetCurrentSemester();

        [HttpPost]
        [Authorize]
        public async Task<List<PersonalListItemModel>> GetSearchResults([FromBody] AdvancedSearch query)
        {
            return await _searchService.GetSearchResults(query);
        }
    }
}
