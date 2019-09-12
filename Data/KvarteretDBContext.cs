using KvarteretBackend.Models;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Data
{
    public class KvarteretDbContext : DbContext
    {
        public DbSet<Grupper> grupper { get; set; }
        public DbSet<Grupper_Admin_Kobling> grupper_admin_kobling { get; set; }
        public DbSet<Grupper_Kurs_Kobling> grupper_kurs_kobling { get; set; }
        public DbSet<Historie> historie { get; set; }
        public DbSet<Historie_Kurs> historie_kurs { get; set; }
        public DbSet<Kurs> kurs { get; set; }
        public DbSet<Paarorende> paarorende { get; set; }
        public DbSet<Personal> personal { get; set; }
        public DbSet<NyttPersonal> nytt_personal { get; set; }
        public DbSet<Personal_Bilde> personal_bilde { get; set; }
        public DbSet<PersonalFil> personal_fil { get; set; }
        public DbSet<Personal_Kort> personal_kort { get; set; }
        public DbSet<Verv> verv { get; set; }
        public DbSet<Registrering> registrering { get; set; }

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