using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

namespace KvarteretBackend.Migrations.KvarteretDb
{
    public partial class _2_nytt_personal : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "grupper",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    aktiv = table.Column<bool>(nullable: false),
                    aktiv_til_og_med = table.Column<int>(nullable: false),
                    beskrivelse = table.Column<string>(nullable: true),
                    id_overgruppe = table.Column<int>(nullable: true),
                    navn = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grupper", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "grupper_admin_kobling",
                columns: table => new
                {
                    id_user = table.Column<int>(nullable: false),
                    id_gruppe = table.Column<int>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grupper_admin_kobling", x => new { x.id_user, x.id_gruppe });
                    table.UniqueConstraint("AK_grupper_admin_kobling_id_gruppe_id_user", x => new { x.id_gruppe, x.id_user });
                });

            migrationBuilder.CreateTable(
                name: "grupper_kurs_kobling",
                columns: table => new
                {
                    id_kurs = table.Column<int>(nullable: false),
                    id_gruppe = table.Column<int>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grupper_kurs_kobling", x => new { x.id_kurs, x.id_gruppe });
                    table.UniqueConstraint("AK_grupper_kurs_kobling_id_gruppe_id_kurs", x => new { x.id_gruppe, x.id_kurs });
                });

            migrationBuilder.CreateTable(
                name: "historie",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    id_gruppe = table.Column<int>(nullable: false),
                    id_personal = table.Column<int>(nullable: false),
                    id_verv = table.Column<int>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false),
                    semester = table.Column<int>(nullable: false),
                    signert_kontrakt = table.Column<bool>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historie", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "historie_kurs",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    gjennomfort_dato = table.Column<int>(nullable: false),
                    id_kurs = table.Column<int>(nullable: false),
                    id_personal = table.Column<int>(nullable: false),
                    opprettet = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historie_kurs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kurs",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    beskrivelse = table.Column<string>(nullable: true),
                    navn = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kurs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "paarorende",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    id_personal = table.Column<int>(nullable: false),
                    navn = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false),
                    telefon = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paarorende", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "personal",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    Discriminator = table.Column<string>(nullable: false),
                    arb_status = table.Column<int>(nullable: true),
                    brukerkonto = table.Column<int>(nullable: true),
                    epost = table.Column<string>(nullable: true),
                    etternavn = table.Column<string>(nullable: true),
                    fodselsdato = table.Column<DateTime>(nullable: true),
                    fornavn = table.Column<string>(nullable: true),
                    gateadresse = table.Column<string>(nullable: true),
                    kjonn = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false),
                    postnummerid = table.Column<int>(nullable: true),
                    telefon = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "personal_bilde",
                columns: table => new
                {
                    id_personal = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    filetype = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false),
                    sha1 = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_bilde", x => x.id_personal);
                });

            migrationBuilder.CreateTable(
                name: "personal_kort",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    id_personal = table.Column<int>(nullable: false),
                    kortnummer = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_kort", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "personal_fil",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    filename = table.Column<string>(nullable: true),
                    filetype = table.Column<string>(nullable: true),
                    gruppekobling = table.Column<int>(nullable: true),
                    id_personal = table.Column<int>(nullable: false),
                    opprettet = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_fil", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "registrering",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    epost = table.Column<string>(nullable: true),
                    opprettet = table.Column<DateTime>(nullable: false),
                    token = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registrering", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "verv",
                columns: table => new
                {
                    id = table.Column<int>(nullable: false)
                        .Annotation("MySql:ValueGeneratedOnAdd", true),
                    id_gruppe = table.Column<int>(nullable: false),
                    opprettet = table.Column<DateTime>(nullable: false),
                    pingvinpoeng = table.Column<int>(nullable: false),
                    verv = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_verv", x => x.id);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "grupper");

            migrationBuilder.DropTable(
                name: "grupper_admin_kobling");

            migrationBuilder.DropTable(
                name: "grupper_kurs_kobling");

            migrationBuilder.DropTable(
                name: "historie");

            migrationBuilder.DropTable(
                name: "historie_kurs");

            migrationBuilder.DropTable(
                name: "kurs");

            migrationBuilder.DropTable(
                name: "paarorende");

            migrationBuilder.DropTable(
                name: "personal");

            migrationBuilder.DropTable(
                name: "personal_bilde");

            migrationBuilder.DropTable(
                name: "personal_kort");

            migrationBuilder.DropTable(
                name: "personal_fil");

            migrationBuilder.DropTable(
                name: "registrering");

            migrationBuilder.DropTable(
                name: "verv");
        }
    }
}
