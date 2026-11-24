namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetInvoice;

public sealed class GetInvoiceQueryHandler : IRequestHandler<GetInvoiceQuery, InvoiceDto>
{
    private readonly IAppDbContext _db;
    private readonly IAppCurrentUser _currentUser;
    private readonly ICurrencyConverter _converter;

    public GetInvoiceQueryHandler(IAppDbContext db, IAppCurrentUser currentUser, ICurrencyConverter converter)
    {
        _db = db;
        _currentUser = currentUser;
        _converter = converter;
    }

    public async Task<InvoiceDto> Handle(GetInvoiceQuery request, CancellationToken ct)
    {
        var isAdmin = _currentUser.IsAdmin;
        var userId = _currentUser.UserId;

        // Another customer's invoice looks missing, so nobody can probe which ids exist.
        var invoice = await _db.Invoices
            .AsNoTracking()
            .Where(x => x.ReservationId == request.ReservationId)
            .Where(x => isAdmin || x.Reservation.Customer.PersonId == userId)
            .Select(x => new InvoiceDto
            {
                Id = x.Id,
                ReservationId = x.ReservationId,
                CarName = x.Reservation.Car.Manufacturer.Name + " " + x.Reservation.Car.CarModel.Name,
                LicensePlate = x.Reservation.Car.LicensePlate,
                CustomerName = x.Reservation.Customer.Person.FirstName + " " + x.Reservation.Customer.Person.LastName,
                PickupDate = x.Reservation.PlannedPickupDate,
                DaysUsed = x.DaysUsed,
                BasePrice = x.BasePrice,
                Discount = x.Discount,
                TotalPrice = x.TotalPrice,
                IssuedAt = x.IssuedAt,
                CurrencyCode = x.Currency.Code,
                CurrencySymbol = x.Currency.Symbol,
                IsPaid = x.Transactions.Any(t => t.Type == TransactionType.Payment),
                Transactions = x.Transactions
                    .OrderBy(t => t.PaidAt)
                    .Select(t => new InvoiceTransactionDto
                    {
                        Id = t.Id,
                        Type = t.Type,
                        PaymentMethod = t.PaymentMethod,
                        ApprovalNumber = t.ApprovalNumber,
                        CurrencyCode = t.Currency.Code,
                        Amount = t.Amount,
                        ExchangeRate = t.ExchangeRate,
                        AmountInBase = t.AmountInBase,
                        PaidAt = t.PaidAt,
                        Reason = t.Reason
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new MarketNotFoundException("Invoice was not found.");

        var payment = invoice.Transactions.FirstOrDefault(t => t.Type == TransactionType.Payment);
        if (payment is not null)
        {
            invoice.AmountDue = payment.Amount;
            invoice.RateToBase = payment.ExchangeRate;
            invoice.RefundedAmount = invoice.Transactions.Where(t => t.Type == TransactionType.Refund).Sum(t => t.Amount);
            invoice.RefundableAmount = payment.Amount - invoice.RefundedAmount;
            return invoice;
        }

        // Not paid yet: show the amount with today's rate. A missing rate only hides the amount.
        try
        {
            var conversion = await _converter.ConvertAsync(invoice.TotalPrice, "BAM", invoice.CurrencyCode, ct: ct);
            invoice.AmountDue = conversion.ConvertedAmount;
            invoice.RateToBase = conversion.ToRateToBase;
        }
        catch (MarketBusinessRuleException)
        {
        }

        return invoice;
    }
}
