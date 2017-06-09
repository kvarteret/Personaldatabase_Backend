using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Utils;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class SearchController : KvarteretController
    {

        public SearchController(KvarteretDBContext context) : base(context)
        {

        }

        [HttpGet]
        public int GetCurrentSemester()
        {
            return SemesterUtils.GetCurrentSemester();
        }

        [HttpPost]
        public List<PersonalListItem> GetSearchResults([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<AdvancedSearch>(json);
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
            
            if (entity.inkluderGrupper.HasValue) {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => _context.Historie.Where(y => y.id_personal == x.id && y.id_gruppe == entity.inkluderGrupper.Value).Count() > 0)
                .Select(x => x.id))));
            }
            if (entity.inkluderNaavaerendeGrupper.HasValue) 
            {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => _context.Historie.Where(y => y.id_personal == x.id && y.id_gruppe == entity.inkluderNaavaerendeGrupper.Value && y.semester == SemesterUtils.GetCurrentSemester()).Count() > 0)
                .Select(x => x.id))));
            }
            if (entity.ekskluderGrupper.HasValue)
            {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => _context.Historie.Where(y => y.id_personal == x.id && y.id_gruppe == entity.ekskluderGrupper.Value).Count() == 0)
                .Select(x => x.id))));
            }
            if (entity.ekskluderNaavaerendeGrupper.HasValue)
            {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => _context.Historie.Where(y => y.id_personal == x.id && y.id_gruppe == entity.ekskluderNaavaerendeGrupper.Value && y.semester == SemesterUtils.GetCurrentSemester()).Count() == 0)
                .Select(x => x.id))));
            }
            if (entity.inkluderKurs.HasValue) {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => _context.Historie_Kurs.Where(y => y.id_personal == x.id && y.id_kurs == entity.inkluderKurs.Value).Count() > 0)
                .Select(x => x.id))));
            }
            if (entity.ekskluderKurs.HasValue) {
                ids = new HashSet<int>(ids.Intersect(new HashSet<int>(_context.Personal
                .Where(x => _context.Historie_Kurs.Where(y => y.id_personal == x.id && y.id_kurs == entity.ekskluderKurs.Value).Count() > 0)
                .Select(x => x.id))));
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

            return _context.Personal.Select(x => new PersonalListItem(x.id, x.fornavn, x.etternavn, x.fodselsdato, x.telefon)).Where(y => ids.Contains(y.id)).ToList();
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