using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ContosoUniversity.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(KvarteretDbContext context, UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager)
        {
            context.Database.EnsureCreated();

            if (!context.Roles.ToList().Any(r => r.Name == AuthConstants.Frivillig))
            {
                var frilligRole = new ApplicationRole { Name = AuthConstants.Frivillig };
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

            var roles = new ApplicationRole[]
            {
                new ApplicationRole{ Name = AuthConstants.Admin },
                new ApplicationRole{ Name = AuthConstants.Gruppeadmin },
                new ApplicationRole { Name = AuthConstants.Frivillig },
            };
            foreach (ApplicationRole r in roles)
            {
                await roleManager.CreateAsync(r);
                Console.WriteLine("Seeded role: " + r.Name);
            }

            var password = "Password123";
            var user = new ApplicationUser { UserName = "admin", Name = "Superadministrator", Email = "superadmin@kvarteret.no" };

            await userManager.CreateAsync(user, password);
            Console.WriteLine("Seeded user: " + user.UserName);

            await userManager.AddToRoleAsync(user, AuthConstants.Admin);
            Console.WriteLine("Seeded user " + user.UserName + " to role " + AuthConstants.Admin);
        }
    }
}