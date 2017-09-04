using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Utils
{
    public class AggregateCalculations
    {
        public static Dictionary<int, int> GetPingvinSummer(HashSet<int> ids, KvarteretDbContext _context)
        {
            Dictionary<int, int> result = new Dictionary<int, int>();
            foreach (int id in ids)
            {
                result.Add(id, 0);
            }
            List<Historie> allHistorie = _context.historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            Dictionary<int, int> vervsummer = new Dictionary<int, int>();
            List<Verv> alleVerv = _context.verv.ToList();
            foreach (Verv verv in alleVerv)
            {
                vervsummer.Add(verv.id, verv.pingvinpoeng);
            }
            foreach (var historie in allHistorie)
            {
                int junct = 0;
                if (historie.id_verv.HasValue)
                {
                    junct = vervsummer[historie.id_verv.Value];
                }
                if (historie.signert_kontrakt)
                {
                    result[historie.id_personal] = result[historie.id_personal] + junct;
                }
            }
            return result;
        }

        public static Dictionary<int, int> GetSisteSemester(HashSet<int> ids, KvarteretDbContext _context)
        {
            Dictionary<int, int> result = new Dictionary<int, int>();
            foreach (int id in ids)
            {
                result.Add(id, 0);
            }
            List<Historie> allHistorie = _context.historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (var historie in allHistorie)
            {
                if (historie.semester > result[historie.id_personal])
                {
                    result[historie.id_personal] = historie.semester;
                }
            }
            return result;
        }
    }
}
