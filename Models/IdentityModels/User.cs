using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace KvarteretBackend.Models.Identity
{
    public class User : IdentityUser<int>
    {
        [StringLength(256)]
        public string Name { get; set; }

        public DateTime LastLogin { get; set; }

        public DateTime Created { get; set; }

        public User() {
            this.LastLogin = DateTime.Now;
            this.Created = DateTime.Now;
        }
    }
}