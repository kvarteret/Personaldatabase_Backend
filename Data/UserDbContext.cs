using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Data
{
    public class UserDbContext : IdentityDbContext<User, Role, int>
    {

        public UserDbContext(DbContextOptions<UserDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Asp Net Identity Tables
            modelBuilder.Entity<User>().Property(u => u.UserName).HasMaxLength(256);
            modelBuilder.Entity<User>().Property(u => u.Email).HasMaxLength(256);
        }
    }
}