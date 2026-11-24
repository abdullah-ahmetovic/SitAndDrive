using Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;

namespace Market.Application.Abstractions;

public interface IInvoicePdfGenerator
{
    byte[] Generate(InvoiceDto invoice);
}
