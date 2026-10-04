using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusBorrowing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Availability",
                table: "Equipment",
                column: "Availability");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Type",
                table: "Equipment",
                column: "Type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Equipment_Availability",
                table: "Equipment");

            migrationBuilder.DropIndex(
                name: "IX_Equipment_Type",
                table: "Equipment");
        }
    }
}
