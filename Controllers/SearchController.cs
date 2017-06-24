using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Utils;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Search;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class SearchController : KvarteretController
    {
        private readonly KvarteretDbContext _context;
        
        public SearchController(
            KvarteretDbContext context,
            UserManager<User> userManager,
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
            HashSet<int> ids = new HashSet<int>(_context.Personal
            .Select(x => x.id));
            if (entity.fodselFor.HasValue) {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => x.fodselsdato.HasValue && x.fodselsdato.Value < entity.fodselFor.Value)
                .Select(x => x.id))));
            }
            if (entity.fodselEtter.HasValue) {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => x.fodselsdato.HasValue && x.fodselsdato.Value > entity.fodselEtter.Value)
                .Select(x => x.id))));
            }
            
            if (entity.inkluderGrupper != null && entity.inkluderGrupper.ids.Count > 0) {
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

            if (entity.pingvinPoengUnder.HasValue || entity.pingvinPoengOver.HasValue) {
                Dictionary<int,int> pingvinpoeng = GetPingvinSummer(ids);
                if (entity.pingvinPoengUnder.HasValue) {
                List<int> idsToRemove = new List<int>();
                    foreach (int id in ids)
                    {
                        if (pingvinpoeng[id] >= entity.pingvinPoengUnder)
                        {
                            idsToRemove.Add(id);
                        }
                    }
                    foreach (int id in idsToRemove)
                    {
                        ids.Remove(id);
                    }
                }
                if (entity.pingvinPoengOver.HasValue) {
                List<int> idsToRemove = new List<int>();
                    foreach (int id in ids)
                    {
                        if (pingvinpoeng[id] <= entity.pingvinPoengOver)
                        {
                            idsToRemove.Add(id);
                        }
                    }
                    foreach (int id in idsToRemove)
                    {
                        ids.Remove(id);
                    }
                }
            }

            return _context.Personal.Select(x => new PersonalListItemModel(x.id, x.fornavn, x.etternavn, x.fodselsdato, x.telefon)).Where(y => ids.Contains(y.id)).ToList();
        }

        private HashSet<int> getInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
        {
            List<HashSet<int>> juncts = new List<HashSet<int>>();
            List<Historie> historie = new List<Historie>();
            if (onlyCurrent)
            {
                historie = _context.Historie.Where(entity => ids.Contains(entity.id_personal) && entity.semester == SemesterUtils.GetCurrentSemester()).ToList();
            }
            else
            {
                historie = _context.Historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            }
            foreach (int gruppe in list.ids)
            {
                HashSet<int> filtered = new HashSet<int>();
                foreach (Historie record in historie)
                {
                    if (record.id_gruppe == gruppe)
                    {
                        filtered.Add(record.id_personal);
                    }
                }
                juncts.Add(filtered);
            }
            HashSet<int> result = juncts[0];
            for (int i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction) {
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
            List<HashSet<int>> juncts = new List<HashSet<int>>();
            List<Historie> historie = new List<Historie>();
            if (onlyCurrent)
            {
                historie = _context.Historie.Where(entity => ids.Contains(entity.id_personal) && entity.semester == SemesterUtils.GetCurrentSemester()).ToList();
            }
            else
            {
                historie = _context.Historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            }
            foreach (int gruppe in list.ids)
            {
                HashSet<int> remove = new HashSet<int>();
                foreach (Historie record in historie)
                {
                    if (record.id_gruppe == gruppe)
                    {
                        remove.Add(record.id_personal);
                    }
                }
                juncts.Add(remove);
            }
            HashSet<int> result = juncts[0];
            for (int i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction) {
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
            List<HashSet<int>> juncts = new List<HashSet<int>>();
            List<Historie_Kurs> historie = _context.Historie_Kurs.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (int kurs in list.ids)
            {
                HashSet<int> filtered = new HashSet<int>();
                foreach (Historie_Kurs record in historie)
                {
                    if (record.id_kurs == kurs)
                    {
                        filtered.Add(record.id_personal);
                    }
                }
                juncts.Add(filtered);
            }
            HashSet<int> result = juncts[0];
            for (int i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction) {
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
            List<HashSet<int>> juncts = new List<HashSet<int>>();
            List<Historie_Kurs> historie = _context.Historie_Kurs.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (int kurs in list.ids)
            {
                HashSet<int> remove = new HashSet<int>();
                foreach (Historie_Kurs record in historie)
                {
                    if (record.id_kurs == kurs)
                    {
                        remove.Add(record.id_personal);
                    }
                }
                juncts.Add(remove);
            }
            HashSet<int> result = juncts[0];
            for (int i = 1; i < juncts.Count; i++)
            {
                if (list.conjunction) {
                    result.UnionWith(juncts[i]);
                }
                else
                {
                    result.IntersectWith(juncts[i]);
                }
            }
            return new HashSet<int>(ids.Except(result));
        }

        private Dictionary<int,int> GetPingvinSummer(HashSet<int> ids)
        {
            Dictionary<int,int> result = new Dictionary<int,int>();
            foreach (int id in ids) {
                result.Add(id, 0);
            }
            List<Historie> allHistorie = _context.Historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (var historie in allHistorie) {
                result[historie.id_personal] = result[historie.id_personal] 
                + _context.Verv.Find(historie.id_verv.Value).pingvinpoeng;
            }
            return result;
        }
        
    }
}