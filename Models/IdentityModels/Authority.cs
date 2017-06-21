using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace KvarteretBackend.Models.Identity
{
    public class Role : IdentityRole<int>
    {
        public Role() { }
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
        public string RoleName { get; set; }
        
        [Required]
        public int UserId { get; set; }
    }

    public class ChangeUserRoleModel
    {
        [Required]
        public string RoleName { get; set; }

        [Required]
        public int UserId { get; set; }
    }
}