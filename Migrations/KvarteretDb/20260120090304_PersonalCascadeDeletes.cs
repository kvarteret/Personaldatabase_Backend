using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KvarteretBackend.Migrations.KvarteretDb
{
    /// <inheritdoc />
    public partial class PersonalCascadeDeletes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_historie_kurs_id_personal",
                table: "historie_kurs",
                column: "id_personal");

            migrationBuilder.CreateIndex(
                name: "IX_paarorende_id_personal",
                table: "paarorende",
                column: "id_personal");

            migrationBuilder.CreateIndex(
                name: "IX_personal_fil_id_personal",
                table: "personal_fil",
                column: "id_personal");

            migrationBuilder.CreateIndex(
                name: "IX_personal_kort_id_personal",
                table: "personal_kort",
                column: "id_personal");

            migrationBuilder.AddForeignKey(
                name: "FK_historie_kurs_personal_id_personal",
                table: "historie_kurs",
                column: "id_personal",
                principalTable: "personal",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_paarorende_personal_id_personal",
                table: "paarorende",
                column: "id_personal",
                principalTable: "personal",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_personal_bilde_personal_id_personal",
                table: "personal_bilde",
                column: "id_personal",
                principalTable: "personal",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_personal_fil_personal_id_personal",
                table: "personal_fil",
                column: "id_personal",
                principalTable: "personal",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_personal_kort_personal_id_personal",
                table: "personal_kort",
                column: "id_personal",
                principalTable: "personal",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_historie_kurs_personal_id_personal",
                table: "historie_kurs");

            migrationBuilder.DropForeignKey(
                name: "FK_paarorende_personal_id_personal",
                table: "paarorende");

            migrationBuilder.DropForeignKey(
                name: "FK_personal_bilde_personal_id_personal",
                table: "personal_bilde");

            migrationBuilder.DropForeignKey(
                name: "FK_personal_fil_personal_id_personal",
                table: "personal_fil");

            migrationBuilder.DropForeignKey(
                name: "FK_personal_kort_personal_id_personal",
                table: "personal_kort");

            migrationBuilder.DropIndex(
                name: "IX_historie_kurs_id_personal",
                table: "historie_kurs");

            migrationBuilder.DropIndex(
                name: "IX_paarorende_id_personal",
                table: "paarorende");

            migrationBuilder.DropIndex(
                name: "IX_personal_fil_id_personal",
                table: "personal_fil");

            migrationBuilder.DropIndex(
                name: "IX_personal_kort_id_personal",
                table: "personal_kort");
        }
    }
}
