using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Reservations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Keep the decision of reservations that were already approved.
            migrationBuilder.Sql("UPDATE Reservations SET Status = 1 WHERE IsApproved = 1");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Reservations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Reservations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE Reservations SET IsApproved = 1 WHERE Status = 1");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Reservations");
        }
    }
}
