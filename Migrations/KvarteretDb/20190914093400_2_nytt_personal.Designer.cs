using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using KvarteretBackend.Data;

namespace KvarteretBackend.Migrations.KvarteretDb
{
    [DbContext(typeof(KvarteretDbContext))]
    [Migration("20190914093400_2_nytt_personal")]
    partial class _2_nytt_personal
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
            modelBuilder
                .HasAnnotation("ProductVersion", "1.1.2");

            modelBuilder.Entity("KvarteretBackend.Models.Database.Grupper", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<bool>("aktiv");

                    b.Property<int>("aktiv_til_og_med");

                    b.Property<string>("beskrivelse");

                    b.Property<int?>("id_overgruppe");

                    b.Property<string>("navn");

                    b.Property<DateTime>("opprettet");

                    b.HasKey("id");

                    b.ToTable("grupper");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Grupper_Admin_Kobling", b =>
                {
                    b.Property<int>("id_user");

                    b.Property<int>("id_gruppe");

                    b.HasKey("id_user", "id_gruppe");

                    b.HasAlternateKey("id_gruppe", "id_user");

                    b.ToTable("grupper_admin_kobling");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Grupper_Kurs_Kobling", b =>
                {
                    b.Property<int>("id_kurs");

                    b.Property<int>("id_gruppe");

                    b.HasKey("id_kurs", "id_gruppe");

                    b.HasAlternateKey("id_gruppe", "id_kurs");

                    b.ToTable("grupper_kurs_kobling");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Historie", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<int>("id_gruppe");

                    b.Property<int>("id_personal");

                    b.Property<int?>("id_verv");

                    b.Property<DateTime>("opprettet");

                    b.Property<int>("semester");

                    b.Property<bool>("signert_kontrakt");

                    b.HasKey("id");

                    b.ToTable("historie");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Historie_Kurs", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<int>("gjennomfort_dato");

                    b.Property<int>("id_kurs");

                    b.Property<int>("id_personal");

                    b.Property<DateTime>("opprettet");

                    b.HasKey("id");

                    b.ToTable("historie_kurs");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Kurs", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<string>("beskrivelse");

                    b.Property<string>("navn");

                    b.Property<DateTime>("opprettet");

                    b.HasKey("id");

                    b.ToTable("kurs");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Paarorende", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<int>("id_personal");

                    b.Property<string>("navn");

                    b.Property<DateTime>("opprettet");

                    b.Property<string>("telefon");

                    b.HasKey("id");

                    b.ToTable("paarorende");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Personal", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<string>("Discriminator")
                        .IsRequired();

                    b.Property<int?>("arb_status");

                    b.Property<int?>("brukerkonto");

                    b.Property<string>("epost");

                    b.Property<string>("etternavn");

                    b.Property<DateTime?>("fodselsdato");

                    b.Property<string>("fornavn");

                    b.Property<string>("gateadresse");

                    b.Property<string>("kjonn");

                    b.Property<DateTime>("opprettet");

                    b.Property<int?>("postnummerid");

                    b.Property<string>("telefon");

                    b.HasKey("id");

                    b.ToTable("personal");

                    b.HasDiscriminator<string>("Discriminator").HasValue("Personal");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Personal_Bilde", b =>
                {
                    b.Property<int>("id_personal")
                        .ValueGeneratedOnAdd();

                    b.Property<string>("filetype");

                    b.Property<DateTime>("opprettet");

                    b.Property<string>("sha1");

                    b.HasKey("id_personal");

                    b.ToTable("personal_bilde");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Personal_Kort", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<int>("id_personal");

                    b.Property<string>("kortnummer");

                    b.Property<DateTime>("opprettet");

                    b.HasKey("id");

                    b.ToTable("personal_kort");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.PersonalFil", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<string>("filename");

                    b.Property<string>("filetype");

                    b.Property<int?>("gruppekobling");

                    b.Property<int>("id_personal");

                    b.Property<DateTime>("opprettet");

                    b.HasKey("id");

                    b.ToTable("personal_fil");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Registrering", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<string>("epost");

                    b.Property<DateTime>("opprettet");

                    b.Property<string>("token");

                    b.HasKey("id");

                    b.ToTable("registrering");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.Verv", b =>
                {
                    b.Property<int>("id")
                        .ValueGeneratedOnAdd();

                    b.Property<int>("id_gruppe");

                    b.Property<DateTime>("opprettet");

                    b.Property<int>("pingvinpoeng");

                    b.Property<string>("verv");

                    b.HasKey("id");

                    b.ToTable("verv");
                });

            modelBuilder.Entity("KvarteretBackend.Models.Database.NyttPersonal", b =>
                {
                    b.HasBaseType("KvarteretBackend.Models.Database.Personal");


                    b.ToTable("NyttPersonal");

                    b.HasDiscriminator().HasValue("NyttPersonal");
                });
        }
    }
}
