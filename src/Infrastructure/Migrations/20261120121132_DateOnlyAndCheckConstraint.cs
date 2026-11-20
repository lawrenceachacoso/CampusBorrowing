using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusBorrowing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DateOnlyAndCheckConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateOnly>(
                name: "ReturnedAt",
                table: "Borrowings",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpectedReturnDate",
                table: "Borrowings",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "BorrowDate",
                table: "Borrowings",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Borrowings_ReturnAfterBorrow",
                table: "Borrowings",
                sql: "\"ExpectedReturnDate\" > \"BorrowDate\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Borrowings_ReturnAfterBorrow",
                table: "Borrowings");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnedAt",
                table: "Borrowings",
                type: "timestamp without time zone",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpectedReturnDate",
                table: "Borrowings",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "BorrowDate",
                table: "Borrowings",
                type: "timestamp without time zone",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");
        }
    }
}
