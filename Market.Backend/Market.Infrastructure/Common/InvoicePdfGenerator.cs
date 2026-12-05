using System.Globalization;
using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Market.Infrastructure.Common;

/// <summary>
/// Builds the invoice PDF with QuestPDF.
/// </summary>
public sealed class InvoicePdfGenerator(TimeProvider clock) : IInvoicePdfGenerator
{
    // The request culture from configuration (Localization:Culture), e.g. 425,00 KM and 24.11.2026.
    private static CultureInfo Culture => CultureInfo.CurrentCulture;

    static InvoicePdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(InvoiceDto invoice) =>
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(12));

                page.Header().Column(column =>
                {
                    column.Item().Text("Sit & Drive").FontSize(22).Bold();
                    column.Item().Text($"Racun #{invoice.Id}").FontSize(16);
                    column.Item().Text($"Datum izdavanja: {IssuedDay(invoice).ToString("dd.MM.yyyy.", Culture)}");
                });

                page.Content().PaddingVertical(1, Unit.Centimetre).Column(column =>
                {
                    column.Spacing(6);

                    Row(column, "Kupac", invoice.CustomerName);
                    Row(column, "Auto", invoice.CarName);
                    Row(column, "Tablica", invoice.LicensePlate);
                    Row(column, "Preuzimanje", invoice.PickupDate.ToString("dd.MM.yyyy.", Culture));
                    Row(column, "Broj dana", invoice.DaysUsed.ToString(Culture));

                    column.Item().PaddingVertical(6).LineHorizontal(1);

                    Row(column, "Osnovica", Money(invoice.BasePrice));
                    Row(column, "Popust", Money(invoice.Discount));
                    Row(column, "Ukupno", Money(invoice.TotalPrice), bold: true);
                });
            });
        }).GeneratePdf();

    // IssuedAt is saved in UTC; the invoice shows the day in BiH (00:30 here is still the previous day in UTC).
    private DateTime IssuedDay(InvoiceDto invoice) => clock.ToLocal(invoice.IssuedAt);

    private static void Row(ColumnDescriptor column, string label, string value, bool bold = false)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label);

            var text = row.RelativeItem().AlignRight().Text(value);

            if (bold)
                text.Bold();
        });
    }

    private static string Money(decimal amount) => $"{amount.ToString("N2", Culture)} KM";
}
