using System.Text;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;
using Market.Infrastructure.Common;

namespace Market.Tests.ReservationTests.UnitTests;

public class InvoicePdfGeneratorTests
{
    [Fact]
    public void Generate_ReturnsPdfFile()
    {
        var invoice = new InvoiceDto
        {
            Id = 1,
            ReservationId = 2,
            CarName = "Volkswagen Golf 7",
            LicensePlate = "E12-K-345",
            CustomerName = "Test Customer",
            PickupDate = new DateTime(2030, 6, 10),
            DaysUsed = 5,
            BasePrice = 425m,
            Discount = 15.50m,
            TotalPrice = 409.50m,
            IssuedAt = new DateTime(2030, 6, 15)
        };

        var pdf = new InvoicePdfGenerator(new BosniaTimeProvider()).Generate(invoice);

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
