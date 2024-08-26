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
            this._context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public int GetCurrentSemester()
        {
            return SemesterUtils.GetCurrentSemester();
        }

        [HttpPost]
        [Authorize]
        public List<PersonalListItemModel> GetSearchResults([FromBody] AdvancedSearch entity)
        {
            var ids = new HashSet<int>(_context.personal
            .Select(x => x.id));
            if (entity.fodselFor.HasValue)
            {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.personal
                .Where(x => x.fodselsdato.HasValue && x.fodselsdato.Value < entity.fodselFor.Value)
                .Select(x => x.id))));
            }
            if (entity.fodselEtter.HasValue)
            {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.personal
                .Where(x => x.fodselsdato.HasValue && x.fodselsdato.Value > entity.fodselEtter.Value)
                .Select(x => x.id))));
            }

            if (entity.inkluderGrupper != null && entity.inkluderGrupper.ids.Count > 0)
            {
                ids = getInkluderGrupperIds(entity.inkluderGrupper, ids, false);
            }
            if (entity.inkluderNaavaerendeGrupper != null && entity.inkluderNaavaerendeGrupper.ids.Count > 0)
            {
                ids = getInkluderGrupperIds(entity.inkluderNaavaerendeGrupper, ids, true);
            }
            if (entity.ekskluderGrupper != null && entity.ekskluderGrupper.ids.Count > 0)
            {
                ids = getEkskluderGrupperIds(entity.ekskluderGrupper, ids, false);
            }
            if (entity.ekskluderNaavaerendeGrupper != null && entity.ekskluderNaavaerendeGrupper.ids.Count > 0)
            {
                ids = getEkskluderGrupperIds(entity.ekskluderNaavaerendeGrupper, ids, true);
            }
            if (entity.inkluderKurs != null && entity.inkluderKurs.ids.Count > 0)
            {
                ids = getInkluderKursIds(entity.inkluderKurs, ids);
            }
            if (entity.ekskluderKurs != null && entity.ekskluderKurs.ids.Count > 0)
            {
                ids = getEkskluderKursIds(entity.ekskluderKurs, ids);
            }

            var pingvinpoeng = AggregateCalculations.GetPingvinSummer(ids, _context);
            var sisteSemester = AggregateCalculations.GetSisteSemester(ids, _context);
            if (entity.pingvinPoengUnder.HasValue || entity.pingvinPoengOver.HasValue)
            {
                if (entity.pingvinPoengUnder.HasValue)
                {
                    var idsToRemove = new List<int>();
                    foreach (var id in ids)
                    {
                        if (pingvinpoeng[id] >= entity.pingvinPoengUnder)
                        {
                            idsToRemove.Add(id);
                        }
                    }
                    foreach (var id in idsToRemove)
                    {
                        ids.Remove(id);
                    }
                }
                if (entity.pingvinPoengOver.HasValue)
                {
                    var idsToRemove = new List<int>();
                    foreach (var id in ids)
                    {
                        if (pingvinpoeng[id] <= entity.pingvinPoengOver)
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

            return _context.personal.Where(y => ids.Contains(y.id))
                .Select(x => new PersonalListItemModel(x.id, x.fornavn, x.etternavn, pingvinpoeng[x.id], sisteSemester[x.id], x.fodselsdato, x.telefon))
                .OrderByDescending(x => x.id)
                .ToList();
        }

        private HashSet<int> getInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            var historie = new List<Historie>();
            if (onlyCurrent)
            {
                historie = _context.historie.Where(entity => ids.Contains(entity.id_personal) && entity.semester == SemesterUtils.GetCurrentSemester()).ToList();
            }
            else
            {
                historie = _context.historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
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

        private HashSet<int> getEkskluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            var juncts = new List<HashSet<int>>();
            var historie = new List<Historie>();
            if (onlyCurrent)
            {
                historie = _context.historie.Where(entity => ids.Contains(entity.id_personal) && entity.semester == SemesterUtils.GetCurrentSemester()).ToList();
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

        private HashSet<int> getInkluderKursIds(FilterList list, HashSet<int> ids)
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

        private HashSet<int> getEkskluderKursIds(FilterList list, HashSet<int> ids)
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