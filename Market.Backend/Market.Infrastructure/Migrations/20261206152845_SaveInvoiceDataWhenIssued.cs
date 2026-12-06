using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SaveInvoiceDataWhenIssued : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CarName",
                table: "Invoices",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "Invoices",
                type: "nvarchar(170)",
                maxLength: 170,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LicensePlate",
                table: "Invoices",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            // Invoices issued before this migration get the car and customer data they have today.
            migrationBuilder.Sql("""
                UPDATE i
                SET i.CarName = m.Name + ' ' + cm.Name,
                    i.LicensePlate = c.LicensePlate,
                    i.CustomerName = p.FirstName + ' ' + p.LastName
                FROM Invoices i
                JOIN Reservations r ON r.Id = i.ReservationId
                JOIN Cars c ON c.Id = r.CarId
                JOIN Manufacturers m ON m.Id = c.ManufacturerId
                JOIN CarModels cm ON cm.Id = c.CarModelId
                JOIN Customers cu ON cu.Id = r.CustomerId
                JOIN Persons p ON p.Id = cu.PersonId;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CarName",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "LicensePlate",
                table: "Invoices");
        }
    }
}
