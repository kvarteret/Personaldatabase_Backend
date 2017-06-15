using Microsoft.AspNetCore.Authorization;

namespace KvarteretBackend.Authorization
{
    public class GruppeadminRequirement : IAuthorizationRequirement {
        
        public int userId { get; set; }
        public int gruppeId { get; set; }

        public GruppeadminRequirement(int userId, int gruppeId)
        {
            this.userId = userId;
            this.gruppeId = gruppeId;
        }
    }
}