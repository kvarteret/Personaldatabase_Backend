using KvarteretBackend.Authorization;
using KvarteretBackend.Models.IdentityModels;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.Identity
{
    public class ApplicationRole : IdentityRole<int>
    {
        public ApplicationRole() { }
    }

    public class AddRoleModel
    {
        [Required]
        [StringLength(256)]
        public string Name { get; set; }
    }

    public class AddUserToRoleModel
    {
        [Required]
        public AccountStatus Status { get; set; }

        [Required]
        public int UserId { get; set; }

        public string AccountStatusToRoleName()
        {
            switch (Status)
            {
                case AccountStatus.ADMIN:
                    return AuthConstants.Admin;
                case AccountStatus.GRUPPEADMIN:
                    return AuthConstants.Gruppeadmin;
                case AccountStatus.FRIVILLIG:
                    return AuthConstants.Frivillig;
                default:
                    return null;
            }
        }
    }

    public class ChangeUserRoleModel
    {
        [Required]
        public AccountStatus Status { get; set; }

        [Required]
        public int UserId { get; set; }

        public string AccountStatusToRoleName()
        {
            switch (Status)
            {
                case AccountStatus.ADMIN:
                    return AuthConstants.Admin;
                case AccountStatus.GRUPPEADMIN:
                    return AuthConstants.Gruppeadmin;
                case AccountStatus.FRIVILLIG:
                    return AuthConstants.Frivillig;
                default:
                    return null;
            }
        }
    }
}