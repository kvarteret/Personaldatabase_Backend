using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Data
{
    public class KvarteretDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
    {
        // Note: DbSet names kept as Norwegian temporarily during migration
        // They will be renamed to English after database migration is complete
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
            builder.Entity<ApplicationUser>().Property(p => p.Id).UseMySqlIdentityColumn();
            builder.Entity<ApplicationUser>().Property(u => u.UserName).HasMaxLength(256);
            builder.Entity<ApplicationUser>().Property(u => u.Email).HasMaxLength(256);

            // ========================================================================
            // ENGLISH TABLE AND COLUMN MAPPINGS
            // Maps Norwegian C# property names to English database names
            // Phase 1: Database migration - rename tables/columns in database
            // Phase 2: Code migration - rename C# properties to match
            // ========================================================================

            // Personal → persons table
            builder.Entity<Personal>(entity =>
            {
                entity.ToTable("persons");
                entity.Property(p => p.fornavn).HasColumnName("first_name");
                entity.Property(p => p.etternavn).HasColumnName("last_name");
                entity.Property(p => p.epost).HasColumnName("email");
                entity.Property(p => p.kjonn).HasColumnName("gender");
                entity.Property(p => p.telefon).HasColumnName("phone");
                entity.Property(p => p.fodselsdato).HasColumnName("birth_date");
                entity.Property(p => p.gateadresse).HasColumnName("street_address");
                entity.Property(p => p.postnummerid).HasColumnName("postal_code");
                entity.Property(p => p.brukerkonto).HasColumnName("user_account_id");
                entity.Property(p => p.arb_status).HasColumnName("employment_status");
                entity.Property(p => p.opprettet).HasColumnName("created_at");
            });

            // Grupper → groups table
            builder.Entity<Grupper>(entity =>
            {
                entity.ToTable("groups");
                entity.Property(g => g.navn).HasColumnName("name");
                entity.Property(g => g.beskrivelse).HasColumnName("description");
                entity.Property(g => g.aktiv).HasColumnName("is_active");
                entity.Property(g => g.aktiv_til_og_med).HasColumnName("active_until_semester");
                entity.Property(g => g.id_overgruppe).HasColumnName("parent_group_id");
                entity.Property(g => g.rabatt_trinn).HasColumnName("discount_level");
                entity.Property(g => g.opprettet).HasColumnName("created_at");
            });

            // Historie → membership_history table
            builder.Entity<Historie>(entity =>
            {
                entity.ToTable("membership_history");
                entity.Property(h => h.id_personal).HasColumnName("person_id");
                entity.Property(h => h.id_gruppe).HasColumnName("group_id");
                entity.Property(h => h.id_verv).HasColumnName("role_id");
                entity.Property(h => h.semester).HasColumnName("semester");
                entity.Property(h => h.signert_kontrakt).HasColumnName("contract_signed");
            });

            // Verv → roles table
            builder.Entity<Verv>(entity =>
            {
                entity.ToTable("roles");
                entity.Property(v => v.id_gruppe).HasColumnName("group_id");
                entity.Property(v => v.verv).HasColumnName("role_name");
                entity.Property(v => v.pingvinpoeng).HasColumnName("pingvin_points");
                entity.Property(v => v.opprettet).HasColumnName("created_at");
            });

            // Kurs → courses table
            builder.Entity<Kurs>(entity =>
            {
                entity.ToTable("courses");
                entity.Property(k => k.navn).HasColumnName("name");
                entity.Property(k => k.beskrivelse).HasColumnName("description");
                entity.Property(k => k.opprettet).HasColumnName("created_at");
            });

            // Paarorende → emergency_contacts table
            builder.Entity<Paarorende>(entity =>
            {
                entity.ToTable("emergency_contacts");
                entity.Property(p => p.id_personal).HasColumnName("person_id");
                entity.Property(p => p.navn).HasColumnName("name");
                entity.Property(p => p.telefon).HasColumnName("phone");
                entity.Property(p => p.opprettet).HasColumnName("created_at");
            });

            // Histoire_Kurs → course_history table
            builder.Entity<Historie_Kurs>(entity =>
            {
                entity.ToTable("course_history");
                entity.Property(hk => hk.id_personal).HasColumnName("person_id");
                entity.Property(hk => hk.id_kurs).HasColumnName("course_id");
                entity.Property(hk => hk.gjennomfort_dato).HasColumnName("completion_date");
                entity.Property(hk => hk.opprettet).HasColumnName("created_at");
            });

            // PersonalFil → person_files table
            builder.Entity<PersonalFil>(entity =>
            {
                entity.ToTable("person_files");
                entity.Property(pf => pf.id_personal).HasColumnName("person_id");
                entity.Property(pf => pf.filename).HasColumnName("filename");  // Already English
                entity.Property(pf => pf.filetype).HasColumnName("file_type");
                entity.Property(pf => pf.gruppekobling).HasColumnName("group_link_id");
                entity.Property(pf => pf.opprettet).HasColumnName("created_at");
            });

            // Personal_Bilde → person_photos table
            builder.Entity<Personal_Bilde>(entity =>
            {
                entity.ToTable("person_photos");
                entity.Property(pb => pb.id_personal).HasColumnName("person_id");
                entity.Property(pb => pb.sha1).HasColumnName("sha1");  // Already English
                entity.Property(pb => pb.filetype).HasColumnName("file_type");
                entity.Property(pb => pb.opprettet).HasColumnName("created_at");
            });

            // Personal_Kort → person_cards table
            builder.Entity<Personal_Kort>(entity =>
            {
                entity.ToTable("person_cards");
                entity.Property(pk => pk.id_personal).HasColumnName("person_id");
                entity.Property(pk => pk.kortnummer).HasColumnName("card_number");
                entity.Property(pk => pk.opprettet).HasColumnName("created_at");
            });

            // Grupper_Admin_Kobling → group_admin_links table
            builder.Entity<Grupper_Admin_Kobling>(entity =>
            {
                entity.ToTable("group_admin_links");
                entity.Property(gak => gak.id_user).HasColumnName("user_id");
                entity.Property(gak => gak.id_gruppe).HasColumnName("group_id");
            });

            // Grupper_Kurs_Kobling → group_course_links table
            builder.Entity<Grupper_Kurs_Kobling>(entity =>
            {
                entity.ToTable("group_course_links");
                entity.Property(gkk => gkk.id_kurs).HasColumnName("course_id");
                entity.Property(gkk => gkk.id_gruppe).HasColumnName("group_id");
            });

            // NyttPersonal - will be removed (obsolete)
            builder.Entity<NyttPersonal>().ToTable("nytt_personal");

            // Registrering - will be removed (obsolete)
            builder.Entity<Registrering>().ToTable("registrering");

            // ========================================================================
            // CONFIGURE CASCADE DELETES
            // Why: Automatic cleanup when parent entity deleted, no manual code needed
            // ========================================================================

            // Personal → Historie (one-to-many)
            // When Personal deleted, delete all their Historie records
            builder.Entity<Personal>()
                .HasMany<Historie>(p => p.historie)
                .WithOne()
                .HasForeignKey(h => h.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            // Personal → Historie_Kurs (one-to-many)
            // When Personal deleted, delete all their course completions
            builder.Entity<Personal>()
                .HasMany<Historie_Kurs>()
                .WithOne()
                .HasForeignKey(hk => hk.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            // Personal → Paarorende (one-to-many)
            // When Personal deleted, delete all their emergency contacts
            builder.Entity<Personal>()
                .HasMany<Paarorende>()
                .WithOne()
                .HasForeignKey(p => p.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            // Personal → Personal_Fil (one-to-many)
            // When Personal deleted, delete all their file records
            builder.Entity<Personal>()
                .HasMany<PersonalFil>()
                .WithOne()
                .HasForeignKey(pf => pf.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            // Personal → Personal_Bilde (one-to-one)
            // When Personal deleted, delete their photo record
            builder.Entity<Personal>()
                .HasOne<Personal_Bilde>()
                .WithOne()
                .HasForeignKey<Personal_Bilde>(pb => pb.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            // Personal → Personal_Kort (one-to-many)
            // When Personal deleted, delete all their card records
            builder.Entity<Personal>()
                .HasMany<Personal_Kort>()
                .WithOne()
                .HasForeignKey(pk => pk.id_personal)
                .OnDelete(DeleteBehavior.Cascade);

            // Historie → Grupper (many-to-one)
            // RESTRICT: Cannot delete Gruppe if it has Historie records
            // Why: Preserve historical data
            builder.Entity<Historie>()
                .HasOne<Grupper>(h => h.gruppe)
                .WithMany()
                .HasForeignKey(h => h.id_gruppe)
                .OnDelete(DeleteBehavior.Restrict);

            // Historie → Verv (many-to-one)
            // SET NULL: If Verv deleted, set historie.id_verv to null
            // Why: Preserve history record, just lose role detail
            builder.Entity<Historie>()
                .HasOne<Verv>(h => h.verv)
                .WithMany()
                .HasForeignKey(h => h.id_verv)
                .OnDelete(DeleteBehavior.SetNull);

            // Grupper → Verv (one-to-many)
            // CASCADE: When Gruppe deleted, delete all its Verv
            builder.Entity<Grupper>()
                .HasMany<Verv>()
                .WithOne()
                .HasForeignKey(v => v.id_gruppe)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure composite keys for junction tables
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