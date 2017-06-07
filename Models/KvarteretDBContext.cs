using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Models
{
    public class KvarteretDBContext : DbContext
    {
        public DbSet<Personal> Personal { get; set; }

        public DbSet<Personal_Bilde> Personal_Bilde { get; set; }

        public DbSet<Personal_Kort> Personal_Kort { get; set; }

        public DbSet<Paarorende> Paarorende { get; set; }

        public DbSet<Grupper> Grupper { get; set; }

        public DbSet<Grupper_Kurs_Kobling> Grupper_Kurs_Kobling { get; set; }

        public DbSet<Kurs> Kurs { get; set; }

        public DbSet<Historie> Historie { get; set; }

        public DbSet<Historie_Kurs> Historie_Kurs { get; set; }

        public DbSet<Verv> Verv { get; set; }

        public DbSet<Administratorer> Administratorer { get; set; }

        public DbSet<Administrator_Restriksjoner> Administrator_Restriksjoner { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Administrator_Restriksjoner>().HasKey(k => new
            {
                k.id_administrator,
                k.id_gruppe,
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

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseMySql("server=dev.duodomain.no;port=3306;uid=root;pwd=Duo1duo2;database=persdb_clone;Allow User Variables=True;");
    }
}