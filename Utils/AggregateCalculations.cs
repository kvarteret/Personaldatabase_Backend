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
            List<Historie> allHistorie = _context.Historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            foreach (var historie in allHistorie)
            {
                result[historie.id_personal] = result[historie.id_personal]
                + _context.Verv.Find(historie.id_verv.Value).pingvinpoeng;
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
            List<Historie> allHistorie = _context.Historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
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
