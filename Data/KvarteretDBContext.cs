using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Data
{
    public class KvarteretDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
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

            // Configure Asp Net Identity Tables
            builder.Entity<Historie>().ToTable("historie");
            builder.Entity<ApplicationUser>().Property(p => p.Id).UseMySqlIdentityColumn();
            builder.Entity<ApplicationUser>().Property(u => u.UserName).HasMaxLength(256);
            builder.Entity<ApplicationUser>().Property(u => u.Email).HasMaxLength(256);
            builder.Entity<Personal>()
                .HasMany<Historie>(h => h.historie)
                .WithOne()
                .HasForeignKey(h => h.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Historie_Kurs>()
                .HasOne<Personal>()
                .WithMany()
                .HasForeignKey(h => h.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Personal_Kort>()
                .HasOne<Personal>()
                .WithMany()
                .HasForeignKey(k => k.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PersonalFil>()
                .HasOne<Personal>()
                .WithMany()
                .HasForeignKey(f => f.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Personal_Bilde>()
                .HasOne<Personal>()
                .WithMany()
                .HasForeignKey(b => b.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Paarorende>()
                .HasOne<Personal>()
                .WithMany()
                .HasForeignKey(p => p.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Historie>()
                .HasOne<Grupper>(h => h.gruppe)
                .WithMany()
                .HasForeignKey(h => h.id_gruppe);

            builder.Entity<Historie>()
                .HasOne<Verv>(h => h.verv)
                .WithMany()
                .HasForeignKey(h => h.id_verv);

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
