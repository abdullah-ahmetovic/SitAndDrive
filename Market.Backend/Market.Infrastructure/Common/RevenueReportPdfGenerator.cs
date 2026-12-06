using System.Globalization;
using Market.Application.Abstractions;
using Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;
using Market.Domain.SitDrive.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Market.Infrastructure.Common;

/// <summary>
/// Builds the revenue report PDF with QuestPDF: every payment and refund of the period and the totals in KM.
/// Texts are without diacritics, like on the invoice, so the default font shows them everywhere.
/// </summary>
public sealed class RevenueReportPdfGenerator : IRevenueReportPdfGenerator
{
    private static CultureInfo Culture => CultureInfo.CurrentCulture;

    static RevenueReportPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(RevenueReportDto report) =>
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(10));

                page.Header().Column(column =>
                {
                    column.Item().Text("Sit & Drive").FontSize(20).Bold();
                    column.Item().Text("Izvještaj o prihodu").FontSize(15);
                    column.Item().Text($"Period: {Day(report.From)} - {Day(report.To)}");
                    column.Item().Text($"Izrađeno: {report.CreatedAt.ToString("dd.MM.yyyy. HH:mm", Culture)}");
                });

                page.Content().PaddingVertical(0.6f, Unit.Centimetre).Column(column =>
                {
                    column.Spacing(8);

                    if (report.Lines.Count == 0)
                        column.Item().Text("U ovom periodu nema uplata ni povrata.");
                    else
                        column.Item().Element(container => LinesTable(container, report));

                    column.Item().PaddingTop(6).LineHorizontal(1);
                    Total(column, "Uplate", Money(report.PaymentsTotal));
                    Total(column, "Povrati", Money(-report.RefundsTotal));
                    Total(column, "Neto prihod", Money(report.NetRevenue), bold: true);
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Strana ");
                    text.CurrentPageNumber();
                    text.Span(" od ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();

    private static void LinesTable(IContainer container, RevenueReportDto report)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(95);  // date
                columns.ConstantColumn(55);  // reservation
                columns.RelativeColumn();    // car
                columns.ConstantColumn(50);  // type
                columns.ConstantColumn(75);  // amount paid
                columns.ConstantColumn(75);  // KM
            });

            table.Header(header =>
            {
                foreach (var title in new[] { "Datum", "Rezerv.", "Auto", "Vrsta" })
                    header.Cell().BorderBottom(1).PaddingBottom(4).Text(title).Bold();

                // The amount columns are aligned right, like their values.
                foreach (var title in new[] { "Iznos", "U KM" })
                    header.Cell().BorderBottom(1).PaddingBottom(4).AlignRight().Text(title).Bold();
            });

            foreach (var line in report.Lines)
            {
                var refund = line.Type == TransactionType.Refund;
                var sign = refund ? -1 : 1;

                table.Cell().PaddingVertical(2).Text(line.PaidAt.ToString("dd.MM.yyyy. HH:mm", Culture));
                table.Cell().PaddingVertical(2).Text($"#{line.ReservationId}");
                table.Cell().PaddingVertical(2).Text(line.CarName);
                table.Cell().PaddingVertical(2).Text(refund ? "Povrat" : "Uplata");
                table.Cell().PaddingVertical(2).AlignRight()
                    .Text($"{(sign * line.Amount).ToString("N2", Culture)} {(line.CurrencyCode == "BAM" ? "KM" : line.CurrencyCode)}");
                table.Cell().PaddingVertical(2).AlignRight().Text(Money(sign * line.AmountInBase));
            }
        });
    }

    private static void Total(ColumnDescriptor column, string label, string value, bool bold = false)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label);
            var text = row.ConstantItem(150).AlignRight().Text(value);
            if (bold)
                text.Bold();
        });
    }

    private static string Day(DateTime day) => day.ToString("dd.MM.yyyy.", Culture);

    private static string Money(decimal amount) => $"{amount.ToString("N2", Culture)} KM";
}
