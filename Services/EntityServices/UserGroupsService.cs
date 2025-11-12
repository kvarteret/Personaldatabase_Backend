using KvarteretBackend.Data;
using KvarteretBackend.Utils;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Services
{
    public class UserGroupsService : IUserGroupsService
    {
        private readonly KvarteretDbContext _context;

        public UserGroupsService(KvarteretDbContext context)
        {
            _context = context;
        }

        public async Task<HashSet<int>> GetAdminGroupIdsAsync(int userId)
        {
            var groupIds = await _context.grupper_admin_kobling
                .Where(x => x.id_user == userId)
                .Select(x => x.id_gruppe)
                .ToListAsync();
            return groupIds.ToHashSet();
        }

        public async Task<HashSet<int>> GetAllowedPersonIdsForGroupsAsync(HashSet<int> groupIds, bool currentOnly = true)
        {
            if (groupIds == null || !groupIds.Any())
            {
                return new HashSet<int>();
            }

            var query = _context.historie
                .Where(h => groupIds.Contains(h.id_gruppe));

            if (currentOnly)
            {
                var currentSemester = SemesterUtils.GetCurrentSemester();
                query = query.Where(h => h.semester == currentSemester);
            }

            var personIds = await query
                .Select(h => h.id_personal)
                .Distinct()
                .ToListAsync();
            return personIds.ToHashSet();
        }
    }
}
