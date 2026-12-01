using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MotoRent.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RentalCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RentalCategories", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "RentalCategories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Пистов / Спортен" },
                    { 2, "Нейкед" },
                    { 3, "Турър" },
                    { 4, "Адвенчър" },
                    { 5, "Ендуро" },
                    { 6, "Круизър / Чопър" },
                    { 7, "Скутер" },
                    { 8, "Друг" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RentalListings_Category",
                table: "RentalListings",
                column: "Category");

            migrationBuilder.AddForeignKey(
                name: "FK_RentalListings_RentalCategories_Category",
                table: "RentalListings",
                column: "Category",
                principalTable: "RentalCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RentalListings_RentalCategories_Category",
                table: "RentalListings");

            migrationBuilder.DropTable(
                name: "RentalCategories");

            migrationBuilder.DropIndex(
                name: "IX_RentalListings_Category",
                table: "RentalListings");
        }
    }
}
