using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecordWhoRejected : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAtUtc",
                table: "Reservations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RejectedByEmployeeId",
                table: "Reservations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_RejectedByEmployeeId",
                table: "Reservations",
                column: "RejectedByEmployeeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_Employees_RejectedByEmployeeId",
                table: "Reservations",
                column: "RejectedByEmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Employees_RejectedByEmployeeId",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_RejectedByEmployeeId",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "RejectedAtUtc",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "RejectedByEmployeeId",
                table: "Reservations");
        }
    }
}
