#nullable enable
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Models.Search;
using KvarteretBackend.Services;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System;
using System.Text.Json;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class SearchController : KvarteretController
    {
        private readonly KvarteretDbContext _context;
        private readonly IUserGroupsService _userGroupsService;

        public SearchController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory,
            IUserGroupsService userGroupsService) : base(userManager, authService, loggerFactory)
        {
            _context = context;
            _userGroupsService = userGroupsService;
        }

        [HttpGet]
        [AllowAnonymous]
        public int GetCurrentSemester() => SemesterUtils.GetCurrentSemester();

        [HttpPost]
        [Authorize]
        public async Task<List<PersonalListItemModel>> GetSearchResults([FromBody] AdvancedSearch query)
        {
            _logger.LogInformation("Searching for personal with query: {@Query}", query);

            // Lager et hashset med alle personer innenfor fodselsperioden
            var ids = _context.personal
                .Where(p => query.fodselFor == null || p.fodselsdato < query.fodselFor)
                .Where(p => query.fodselEtter == null || p.fodselsdato > query.fodselEtter)
                .Select(x => x.id)
                .ToHashSet();

            // Filtrerer etter grupper spesifisert til å enten ekskluderes eller inkluderes
            if (query.inkluderGrupper != null && query.inkluderGrupper.ids.Count > 0)
            {
                ids = GetInkluderGrupperIds(query.inkluderGrupper, ids, false);
            }
            if (query.inkluderNaavaerendeGrupper != null && query.inkluderNaavaerendeGrupper.ids.Count > 0)
            {
                ids = GetInkluderGrupperIds(query.inkluderNaavaerendeGrupper, ids, true);
            }
            if (query.ekskluderGrupper != null && query.ekskluderGrupper.ids.Count > 0)
            {
                ids = GetEkskluderGrupperIds(query.ekskluderGrupper, ids, false);
            }
            if (query.ekskluderNaavaerendeGrupper != null && query.ekskluderNaavaerendeGrupper.ids.Count > 0)
            {
                ids = GetEkskluderGrupperIds(query.ekskluderNaavaerendeGrupper, ids, true);
            }
            if (query.inkluderKurs != null && query.inkluderKurs.ids.Count > 0)
            {
                ids = GetInkluderKursIds(query.inkluderKurs, ids);
            }
            if (query.ekskluderKurs != null && query.ekskluderKurs.ids.Count > 0)
            {
                ids = GetEkskluderKursIds(query.ekskluderKurs, ids);
            }

            // Apply group filtering for non-admin users
            if (!User.IsInRole(AuthConstants.Admin))
            {
                var currentUserId = await GetCurrentUserIdAsync();
                var groupIds = await _userGroupsService.GetAdminGroupIdsAsync(currentUserId);
                var allowedPersonIds = await _userGroupsService.GetAllowedPersonIdsForGroupsAsync(groupIds, false);
                ids.IntersectWith(allowedPersonIds);
            }

            // Kalkulerer pingvinPoengSum for alle personer
            var pingvinPoeng = await AggregateCalculations.GetPingvinSummer(ids, _context);
            var sisteSemester = await AggregateCalculations.GetSisteSemester(ids, _context);

            // Filtrerer etter pingvinPoengSum
            if (query.pingvinPoengUnder.HasValue)
            {
                ids.RemoveWhere(id => pingvinPoeng[id] >= query.pingvinPoengUnder);
            }
            if (query.pingvinPoengOver.HasValue)
            {
                ids.RemoveWhere(id => pingvinPoeng[id] <= query.pingvinPoengOver);
            }

            // Bygger og returnerer objektet med alle personer som passer kriteriene
            var result = await _context.personal
                .Where(y => ids.Contains(y.id))
                .OrderByDescending(x => x.id)
                .Select(x => new PersonalListItemModel(
                    x.id,
                    x.fornavn,
                    x.etternavn,
                    pingvinPoeng[x.id],
                    sisteSemester[x.id],
                    x.fodselsdato,
                    x.telefon
                ))
                .ToListAsync();
            return result;
        }

        private HashSet<int> GetInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            List<Historie> historie;
            if (onlyCurrent)
            {
                historie = _context.historie.Where(entity =>
                        ids.Contains(entity.id_personal) &&
                        entity.semester == SemesterUtils.GetCurrentSemester(null))
                    .ToList();
            }
            else
            {
                historie = _context.historie
                    .Where(entity => ids.Contains(entity.id_personal))
                    .ToList();
            }
            foreach (var gruppe in list.ids)
            {
                var filtered = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_gruppe == gruppe)
                    {
                        filtered.Add(record.id_personal);
                    }
                }
                juncts.Add(filtered);
            }
            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.IntersectWith(juncts[i]);
                }
                else
                {
                    result.UnionWith(juncts[i]);
                }
            }
            return new HashSet<int>(result.Intersect(ids));
        }

        private HashSet<int> GetEkskluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            var historie = new List<Historie>();
            if (onlyCurrent)
            {
                historie = _context.historie.Where(entity => ids.Contains(entity.id_personal) && entity.semester == SemesterUtils.GetCurrentSemester(null)).ToList();
            }
            else
            {
                historie = _context.historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            }
            foreach (var gruppe in list.ids)
            {
                var remove = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_gruppe == gruppe)
                    {
                        remove.Add(record.id_personal);
                    }
                }
                juncts.Add(remove);
            }
            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.UnionWith(juncts[i]);
                }
                else
                {
                    result.IntersectWith(juncts[i]);
                }
            }
            return new HashSet<int>(ids.Except(result));
        }

        private HashSet<int> GetInkluderKursIds(FilterList list, HashSet<int> ids)
        {
            var juncts = new List<HashSet<int>>();
            var historie = _context.historie_kurs.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (var kurs in list.ids)
            {
                var filtered = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_kurs == kurs)
                    {
                        filtered.Add(record.id_personal);
                    }
                }
                juncts.Add(filtered);
            }
            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.IntersectWith(juncts[i]);
                }
                else
                {
                    result.UnionWith(juncts[i]);
                }
            }
            return new HashSet<int>(result.Intersect(ids));
        }

        private HashSet<int> GetEkskluderKursIds(FilterList list, HashSet<int> ids)
        {
            var juncts = new List<HashSet<int>>();
            var historie = _context.historie_kurs.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (var kurs in list.ids)
            {
                var remove = new HashSet<int>();
                foreach (var record in historie)
                {
                    if (record.id_kurs == kurs)
                    {
                        remove.Add(record.id_personal);
                    }
                }
                juncts.Add(remove);
            }
            var result = juncts[0];
            for (var i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction)
                {
                    result.UnionWith(juncts[i]);
                }
                else
                {
                    result.IntersectWith(juncts[i]);
                }
            }
            return new HashSet<int>(ids.Except(result));
        }
    }
}