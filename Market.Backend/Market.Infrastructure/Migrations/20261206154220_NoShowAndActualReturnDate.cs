using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NoShowAndActualReturnDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ActualReturnDate",
                table: "Reservations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NoShowAtUtc",
                table: "Reservations",
                type: "datetime2",
                nullable: true);

            // Rentals closed before this migration: the return day was not saved, so it is taken from the
            // billed days (pickup + days used), the closest value the database has.
            migrationBuilder.Sql("""
                UPDATE r
                SET r.ActualReturnDate = DATEADD(day, i.DaysUsed, r.PlannedPickupDate)
                FROM Reservations r
                JOIN Invoices i ON i.ReservationId = r.Id
                WHERE r.ActualReturnDate IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActualReturnDate",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "NoShowAtUtc",
                table: "Reservations");
        }
    }
}
