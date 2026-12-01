using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MotoRent.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMotorcycleSpecifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EngineDisplacementCc",
                table: "RentalListings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PowerHp",
                table: "RentalListings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequiredLicenseCategory",
                table: "RentalListings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "RentalListings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EngineDisplacementCc",
                table: "RentalListings");

            migrationBuilder.DropColumn(
                name: "PowerHp",
                table: "RentalListings");

            migrationBuilder.DropColumn(
                name: "RequiredLicenseCategory",
                table: "RentalListings");

            migrationBuilder.DropColumn(
                name: "Year",
                table: "RentalListings");
        }
    }
}
