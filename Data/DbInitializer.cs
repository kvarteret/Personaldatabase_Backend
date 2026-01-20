using System;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace KvarteretBackend.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(KvarteretDbContext context, UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager)
        {
            await context.Database.EnsureCreatedAsync();

            var roles = new ApplicationRole[]
            {
                new ApplicationRole{ Name = AuthConstants.Admin },
                new ApplicationRole{ Name = AuthConstants.Gruppeadmin },
                new ApplicationRole { Name = AuthConstants.Frivillig },
            };
            foreach (var r in roles)
            {
                if (await roleManager.RoleExistsAsync(r.Name))
                {
                    continue;
                }
                await roleManager.CreateAsync(r);
                Console.WriteLine("Seeded role: " + r.Name);
            }

            var password = "Password123";
            var user = await userManager.FindByNameAsync("admin");
            if (user == null)
            {
                user = new ApplicationUser { UserName = "admin", Name = "Superadministrator", Email = "superadmin@kvarteret.no" };
                await userManager.CreateAsync(user, password);
                Console.WriteLine("Seeded user: " + user.UserName);
            }
            else
            {
                Console.WriteLine("Seeded user already exists: " + user.UserName);
            }

            if (!await userManager.IsInRoleAsync(user, AuthConstants.Admin))
            {
                await userManager.AddToRoleAsync(user, AuthConstants.Admin);
                Console.WriteLine("Seeded user " + user.UserName + " to role " + AuthConstants.Admin);
            }
        }
    }
}
