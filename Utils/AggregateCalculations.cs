using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using System.Collections.Generic;
using System.Linq;

namespace KvarteretBackend.Utils
{
    public class AggregateCalculations
    {
        public static Dictionary<int, int> GetPingvinSummer(HashSet<int> ids, KvarteretDbContext _context)
        {
            var result = new Dictionary<int, int>();
            foreach (var id in ids)
            {
                result.Add(id, 0);
            }
            var allHistorie = _context.historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
            var vervsummer = new Dictionary<int, int>();
            var alleVerv = _context.verv.ToList();
            foreach (var verv in alleVerv)
            {
                vervsummer.Add(verv.id, verv.pingvinpoeng);
            }
            foreach (var historie in allHistorie)
            {
                if (historie.signert_kontrakt && historie.id_verv.HasValue)
                {
                    result[historie.id_personal] = result[historie.id_personal] + vervsummer[historie.id_verv.Value];
                }
            }
            return result;
        }

        public static Dictionary<int, int> GetSisteSemester(HashSet<int> ids, KvarteretDbContext _context)
        {
            var result = new Dictionary<int, int>();
            foreach (var id in ids)
            {
                result.Add(id, 0);
            }
            var allHistorie = _context.historie.Where(entity => ids.Contains(entity.id_personal)).ToList();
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
