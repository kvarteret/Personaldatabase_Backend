using KvarteretBackend.Data;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Utils
{
    public static class AggregateCalculations
    {
        public static async Task<Dictionary<int, int>> GetPingvinSummer(HashSet<int> ids, KvarteretDbContext context)
        {
            var result = ids.ToDictionary(id => id, id => 0);
            var allSignedHistory = await context.historie
                .Where(entity => ids.Contains(entity.id_personal))
                .Where(entity => entity.signert_kontrakt && entity.id_verv != null)
                .ToListAsync();
            var vervsummer = await context.verv.ToDictionaryAsync(verv => verv.id, verv => verv.pingvinpoeng);
            foreach (var historie in allSignedHistory)
            {
                result[historie.id_personal] += vervsummer[historie.id_verv.Value];
            }
            return result;
        }

        public static async Task<Dictionary<int, int>> GetSisteSemester(HashSet<int> ids, KvarteretDbContext context)
        {
            var result = ids.ToDictionary(id => id, id => 0);
            var allHistorie = await context.historie.Where(entity => ids.Contains(entity.id_personal)).ToListAsync();
            foreach (var historie in allHistorie.Where(historie => historie.semester > result[historie.id_personal]))
            {
                result[historie.id_personal] = historie.semester;
            }
            return result;
        }
    }
}
