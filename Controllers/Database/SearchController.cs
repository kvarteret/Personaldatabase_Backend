using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Search;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;


namespace KvarteretBackend.Controllers.Database {
    [Route ("api/[controller]/[action]")]
    public class SearchController : DatabaseController {

        public SearchController (KvarteretDbContext context) : base (context) {

        }

        [HttpGet]
        public int GetCurrentSemester () {
            return SemesterUtils.GetCurrentSemester ();
        }

        [HttpPost]
        public List<PersonalListItem> GetSearchResults ([FromBody] string json) {
            var entity = JsonConvert.DeserializeObject<AdvancedSearch> (json);
            HashSet<int> ids = new HashSet<int> (_context.Personal
                .Select (x => x.id));
            ids = new HashSet<int> ();
            ids.Add (5);
            ids.Add (12);
            ids.Add (2560);
            ids.Add (4560);
            ids.Add (457);
            if (entity.fodselFor.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => x.fodselsdato.HasValue && x.fodselsdato.Value < entity.fodselFor.Value)
                    .Select (x => x.id)));
            }
            if (entity.fodselEtter.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => x.fodselsdato.HasValue && x.fodselsdato.Value > entity.fodselEtter.Value)
                    .Select (x => x.id)));
            }
            PersonalController controller = new PersonalController (_context);
            if (entity.pingvinPoengUnder.HasValue) {
                List<int> idsToRemove = new List<int> ();
                foreach (int id in ids) {
                    if (controller.GetPingvinSum (id) >= entity.pingvinPoengUnder) {
                        idsToRemove.Add (id);
                    }
                }
                foreach (int id in idsToRemove) {
                    ids.Remove (id);
                }
            }
            if (entity.pingvinPoengOver.HasValue) {
                List<int> idsToRemove = new List<int> ();
                foreach (int id in ids) {
                    if (controller.GetPingvinSum (id) <= entity.pingvinPoengOver) {
                        idsToRemove.Add (id);
                    }
                }
                foreach (int id in idsToRemove) {
                    ids.Remove (id);
                }
            }
            if (entity.inkluderGrupper.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => _context.Historie.Where (y => y.id_personal == x.id && y.id_gruppe == entity.inkluderGrupper.Value).Count () > 0)
                    .Select (x => x.id)));
            }
            if (entity.inkluderNåværendeGrupper.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => _context.Historie.Where (y => y.id_personal == x.id && y.id_gruppe == entity.inkluderNåværendeGrupper.Value && y.semester == SemesterUtils.GetCurrentSemester ()).Count () > 0)
                    .Select (x => x.id)));
            }
            if (entity.ekskluderGrupper.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => _context.Historie.Where (y => y.id_personal == x.id && y.id_gruppe == entity.ekskluderGrupper.Value).Count () == 0)
                    .Select (x => x.id)));
            }
            if (entity.ekskluderGrupper.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => _context.Historie.Where (y => y.id_personal == x.id && y.id_gruppe == entity.ekskluderNåværendeGrupper.Value && y.semester == SemesterUtils.GetCurrentSemester ()).Count () == 0)
                    .Select (x => x.id)));
            }
            if (entity.inkluderKurs.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => _context.Historie_Kurs.Where (y => y.id_personal == x.id && y.id == entity.inkluderKurs.Value).Count () > 0)
                    .Select (x => x.id)));
            }
            if (entity.ekskluderKurs.HasValue) {
                ids.Intersect (new HashSet<int> (_context.Personal
                    .Where (x => _context.Historie_Kurs.Where (y => y.id_personal == x.id && y.id == entity.ekskluderKurs.Value).Count () > 0)
                    .Select (x => x.id)));
            }

            return _context.Personal.Select (x => new PersonalListItem (x.id, x.fornavn, x.etternavn, x.fodselsdato, x.telefon)).Where (y => ids.Contains (y.id)).ToList ();
        }

    }
}