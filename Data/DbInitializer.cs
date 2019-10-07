using System;
using System.Linq;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace ContosoUniversity.Data
{
    public static class DbInitializer
    {
        public static async void Initialize(IdentityDbContext context, UserManager<User> userManager, RoleManager<Role> roleManager)
        {
            context.Database.EnsureCreated();

            if (!context.Roles.ToList().Any(r => r.Name == AuthConstants.Frivillig))
            {
                var frilligRole = new Role { Name = AuthConstants.Frivillig };
                await roleManager.CreateAsync(frilligRole);
                Console.WriteLine("Seeded role: " + frilligRole.Name);
            }
            // Look for a user entity
            if (context.Users.Any())
            {
                Console.WriteLine("Seeding not required.");
                return; // DB has been seeded
            }
            Console.WriteLine("Starting seed.");

            var roles = new Role[]
            {
                new Role{ Name = AuthConstants.Admin },
                new Role{ Name = AuthConstants.Gruppeadmin },
                new Role { Name = AuthConstants.Frivillig },
            };
            foreach (Role r in roles)
            {
                await roleManager.CreateAsync(r);
                Console.WriteLine("Seeded role: " + r.Name);
            }

            var password = "Password123";
            var user = new User { UserName = "admin", Name = "Superadministrator", Email = "superadmin@kvarteret.no" };

            await userManager.CreateAsync(user, password);
            Console.WriteLine("Seeded user: " + user.UserName);

            await userManager.AddToRoleAsync(user, AuthConstants.Admin);
            Console.WriteLine("Seeded user " + user.UserName + " to role " + AuthConstants.Admin);
        }
    }
}