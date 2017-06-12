using System.ComponentModel.DataAnnotations;

namespace KvarteretBackend.Models.JsonModels
{
    public class AddRoleModel
    {
        [Required]
        [StringLength(256)]
        public string Name { get; set; }
    }

    public class AddUserToRoleModel
    {
        public string RoleName { get; set; }

        public int? UserId { get; set; }

        public string Username { get; set; }
    }
}