using System.Collections.Generic;
using System.Threading.Tasks;

namespace KvarteretBackend.Services
{
    public interface IUserGroupsService
    {
        /// <summary>
        /// Gets the group IDs that the specified user administers
        /// </summary>
        /// <param name="userId">The user ID to check</param>
        /// <returns>HashSet of group IDs the user administers</returns>
        Task<HashSet<int>> GetAdminGroupIdsAsync(int userId);

        /// <summary>
        /// Gets the person IDs that belong to the specified groups
        /// </summary>
        /// <param name="groupIds">The group IDs to check</param>
        /// <param name="currentOnly">If true, only include current semester members</param>
        /// <returns>HashSet of person IDs in the groups</returns>
        Task<HashSet<int>> GetAllowedPersonIdsForGroupsAsync(HashSet<int> groupIds, bool currentOnly = true);
    }
}
