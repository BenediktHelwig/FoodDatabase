using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodDatabase.App.Migrations
{
    /// <inheritdoc />
    public partial class MindestbestandAmLebensmittel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MindestbestandMenge",
                table: "ProduktInstanzen");

            migrationBuilder.AddColumn<decimal>(
                name: "MindestbestandMenge",
                table: "LebensmittelKatalog",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MindestbestandMenge",
                table: "LebensmittelKatalog");

            migrationBuilder.AddColumn<decimal>(
                name: "MindestbestandMenge",
                table: "ProduktInstanzen",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
