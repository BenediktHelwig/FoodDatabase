using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodDatabase.App.Migrations
{
    /// <inheritdoc />
    public partial class NaehrwertEinsZuEins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LebensmittelKatalog_Nährwerte_NährwertId",
                table: "LebensmittelKatalog");

            migrationBuilder.DropIndex(
                name: "IX_LebensmittelKatalog_NährwertId",
                table: "LebensmittelKatalog");

            migrationBuilder.DropColumn(
                name: "NährwertId",
                table: "LebensmittelKatalog");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NährwertId",
                table: "LebensmittelKatalog",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_LebensmittelKatalog_NährwertId",
                table: "LebensmittelKatalog",
                column: "NährwertId");

            migrationBuilder.AddForeignKey(
                name: "FK_LebensmittelKatalog_Nährwerte_NährwertId",
                table: "LebensmittelKatalog",
                column: "NährwertId",
                principalTable: "Nährwerte",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
