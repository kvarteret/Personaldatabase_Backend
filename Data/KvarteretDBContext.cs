using KvarteretBackend.Models;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Data
{
    public class KvarteretDbContext : DbContext
    {
        public DbSet<Grupper> Grupper { get; set; }
        public DbSet<Grupper_Admin_Kobling> Grupper_Admin_Kobling { get; set; }
        public DbSet<Grupper_Kurs_Kobling> Grupper_Kurs_Kobling { get; set; }
        public DbSet<Historie> Historie { get; set; }
        public DbSet<Historie_Kurs> Historie_Kurs { get; set; }
        public DbSet<Kurs> Kurs { get; set; }
        public DbSet<Paarorende> Paarorende { get; set; }
        public DbSet<Personal> Personal { get; set; }
        public DbSet<Personal_Bilde> Personal_Bilde { get; set; }
        public DbSet<PersonalFil> Personal_Fil { get; set; }
        public DbSet<Personal_Kort> Personal_Kort { get; set; }
        public DbSet<Verv> Verv { get; set; }

        public KvarteretDbContext(DbContextOptions<KvarteretDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Grupper_Admin_Kobling>().HasKey(k => new
            {
                k.id_user,
                k.id_gruppe
            });

            builder.Entity<Grupper_Kurs_Kobling>().HasKey(k => new
            {
                k.id_kurs,
                k.id_gruppe
            });

            builder.Entity<Personal_Bilde>().HasKey(k => new
            {
                k.id_personal
            });
        }
    }
}