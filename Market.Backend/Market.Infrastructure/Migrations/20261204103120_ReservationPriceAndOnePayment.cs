using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReservationPriceAndOnePayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_InvoiceId",
                table: "Transactions");

            migrationBuilder.AddColumn<decimal>(
                name: "DailyPrice",
                table: "Reservations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Existing reservations get the price they were billed at (from the invoice), or else the car's
            // current price, which is what they would have been billed at before this column existed.
            migrationBuilder.Sql(@"
UPDATE r SET r.DailyPrice = c.DailyPrice
FROM Reservations r JOIN Cars c ON c.Id = r.CarId;

UPDATE r SET r.DailyPrice = i.BasePrice / i.DaysUsed
FROM Reservations r JOIN Invoices i ON i.ReservationId = r.Id
WHERE i.DaysUsed > 0;");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_InvoiceId_OnePayment",
                table: "Transactions",
                column: "InvoiceId",
                unique: true,
                filter: "[Type] = 0 AND [IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_InvoiceId_OnePayment",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DailyPrice",
                table: "Reservations");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_InvoiceId",
                table: "Transactions",
                column: "InvoiceId");
        }
    }
}
