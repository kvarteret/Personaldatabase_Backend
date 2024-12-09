#nullable enable
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Models.Search;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class SearchController : KvarteretController
    {
        private readonly KvarteretDbContext _context;

        public SearchController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public int GetCurrentSemester() => SemesterUtils.GetCurrentSemester();

        [HttpPost]
        [Authorize]
        public async Task<List<PersonalListItemModel>> GetSearchResults(AdvancedSearch query)
        {
            var ids = _context.personal
                .Where(p => query.fodselFor == null || p.fodselsdato < query.fodselFor)
                .Where(p => query.fodselEtter == null || p.fodselsdato > query.fodselEtter)
                .Select(x => x.id)
                .ToHashSet();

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

            var pingvinpoeng = AggregateCalculations.GetPingvinSummer(ids, _context);
            var sisteSemester = AggregateCalculations.GetSisteSemester(ids, _context);
            if (query.pingvinPoengUnder.HasValue || query.pingvinPoengOver.HasValue)
            {
                if (query.pingvinPoengUnder.HasValue)
                {
                    var idsToRemove = new List<int>();
                    foreach (var id in ids)
                    {
                        if (pingvinpoeng[id] >= query.pingvinPoengUnder)
                        {
                            idsToRemove.Add(id);
                        }
                    }
                    foreach (var id in idsToRemove)
                    {
                        ids.Remove(id);
                    }
                }
                if (query.pingvinPoengOver.HasValue)
                {
                    var idsToRemove = new List<int>();
                    foreach (var id in ids)
                    {
                        if (pingvinpoeng[id] <= query.pingvinPoengOver)
                        {
                            idsToRemove.Add(id);
                        }
                    }
                    foreach (var id in idsToRemove)
                    {
                        ids.Remove(id);
                    }
                }
            }

            return await _context.personal
                .Where(y => ids.Contains(y.id))
                .OrderByDescending(x => x.id)
                .Select(x => new PersonalListItemModel(
                    x.id,
                    x.fornavn,
                    x.etternavn,
                    pingvinpoeng[x.id],
                    sisteSemester[x.id],
                    x.fodselsdato,
                    x.telefon
                ))
                .ToListAsync();
        }

        private HashSet<int> GetInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            var historie = new List<Historie>();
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