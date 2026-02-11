using System;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Authorization;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ILogger logger,
            bool isDevelopment)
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
                logger.LogInformation("Seeded role: {RoleName}", r.Name);
            }

            var password = "Password123";
            var user = await userManager.FindByNameAsync("admin");
            if (user == null)
            {
                user = new ApplicationUser { UserName = "admin", Name = "Superadministrator", Email = "superadmin@kvarteret.no" };
                await userManager.CreateAsync(user, password);
                logger.LogInformation("Seeded user: {UserName}", user.UserName);
            }
            else
            {
                logger.LogInformation("Seeded user already exists: {UserName}", user.UserName);
            }

            if (!await userManager.IsInRoleAsync(user, AuthConstants.Admin))
            {
                await userManager.AddToRoleAsync(user, AuthConstants.Admin);
                logger.LogInformation("Seeded user {UserName} to role {RoleName}", user.UserName, AuthConstants.Admin);
            }

            if (!isDevelopment)
            {
                return;
            }

            var hasDummy = context.personal.Any(p => p.epost == "demo1@kvarteret.no");
            if (hasDummy)
            {
                return;
            }

            await SeedDummyData(context, user, logger);
        }

        private static async Task SeedDummyData(
            KvarteretDbContext context,
            ApplicationUser adminUser,
            ILogger logger)
        {
            var grupper = new[]
            {
                new Grupper { navn = "Demo Gruppe", beskrivelse = "Dummygruppe for dev", aktiv = true, rabatt_trinn = 3 },
                new Grupper { navn = "Opplæring", beskrivelse = "Kurs og opplæring", aktiv = true, rabatt_trinn = 2 }
            };
            context.grupper.AddRange(grupper);

            var kurs = new[]
            {
                new Kurs { navn = "Brannvern", beskrivelse = "Grunnkurs brannvern" },
                new Kurs { navn = "Vaktopplæring", beskrivelse = "Sikkerhet og rutiner" }
            };
            context.kurs.AddRange(kurs);

            await context.SaveChangesAsync();

            var verv = new[]
            {
                new Verv { verv = "Vakt", id_gruppe = grupper[0].id, pingvinpoeng = 10 },
                new Verv { verv = "Bar", id_gruppe = grupper[0].id, pingvinpoeng = 8 },
                new Verv { verv = "Instruktør", id_gruppe = grupper[1].id, pingvinpoeng = 12 }
            };
            context.verv.AddRange(verv);

            var personal = new[]
            {
                new Personal
                {
                    fornavn = "Demo",
                    etternavn = "Person",
                    epost = "demo1@kvarteret.no",
                    kjonn = "U",
                    telefon = "00000001",
                    fodselsdato = new DateTime(1998, 1, 1),
                    gateadresse = "Demogata 1",
                    postnummerid = "5000",
                    opprettet = DateTime.UtcNow
                },
                new Personal
                {
                    fornavn = "Test",
                    etternavn = "Bruker",
                    epost = "demo2@kvarteret.no",
                    kjonn = "U",
                    telefon = "00000002",
                    fodselsdato = new DateTime(1996, 6, 15),
                    gateadresse = "Testveien 2",
                    postnummerid = "5001",
                    opprettet = DateTime.UtcNow
                }
            };
            context.personal.AddRange(personal);

            var nyttPersonal = new NyttPersonal
            {
                fornavn = "Ny",
                etternavn = "Frivillig",
                epost = "ny@kvarteret.no",
                kjonn = "U",
                telefon = "00000003",
                fodselsdato = new DateTime(2000, 4, 10),
                gateadresse = "Nyveien 3",
                postnummerid = "5002",
                opprettet = DateTime.UtcNow
            };
            context.nytt_personal.Add(nyttPersonal);

            await context.SaveChangesAsync();

            var semester = SemesterUtils.GetCurrentSemester(null);
            context.historie.AddRange(
                new Historie
                {
                    id_personal = personal[0].id,
                    id_gruppe = grupper[0].id,
                    id_verv = verv[0].id,
                    semester = semester,
                    signert_kontrakt = true
                },
                new Historie
                {
                    id_personal = personal[1].id,
                    id_gruppe = grupper[0].id,
                    id_verv = verv[1].id,
                    semester = semester,
                    signert_kontrakt = true
                });

            context.historie_kurs.Add(new Historie_Kurs
            {
                id_personal = personal[0].id,
                id_kurs = kurs[0].id,
                gjennomfort_dato = semester
            });

            context.paarorende.Add(new Paarorende
            {
                id_personal = personal[0].id,
                navn = "Pårørende Demo",
                telefon = "11111111"
            });

            context.personal_kort.AddRange(
                new Personal_Kort { id_personal = personal[0].id, kortnummer = "DEMO-001" },
                new Personal_Kort { id_personal = personal[1].id, kortnummer = "DEMO-002" });

            context.personal_bilde.Add(new Personal_Bilde(personal[0].id, "dummysha1", "jpg"));

            context.personal_fil.Add(new PersonalFil(personal[0].id, grupper[0].id, "dummy.txt", "txt"));

            context.grupper_admin_kobling.Add(new Grupper_Admin_Kobling(adminUser.Id, grupper[0].id));
            context.grupper_kurs_kobling.Add(new Grupper_Kurs_Kobling(kurs[0].id, grupper[0].id));

            context.registrering.Add(new Registrering
            {
                token = "demo-token",
                epost = "registrering@kvarteret.no"
            });

            await context.SaveChangesAsync();
            logger.LogInformation("Seeded dummy data for development");
        }
    }
}
