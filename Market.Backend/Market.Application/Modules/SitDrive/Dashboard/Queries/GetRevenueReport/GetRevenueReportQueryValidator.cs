namespace Market.Application.Modules.SitDrive.Dashboard.Queries.GetRevenueReport;

public sealed class GetRevenueReportQueryValidator : AbstractValidator<GetRevenueReportQuery>
{
    public GetRevenueReportQueryValidator()
    {
        RuleFor(x => x.From)
            .NotEmpty().WithMessage("Unesite datum od.");

        RuleFor(x => x.To)
            .NotEmpty().WithMessage("Unesite datum do.")
            .GreaterThanOrEqualTo(x => x.From).WithMessage("Datum do ne može biti prije datuma od.");

        RuleFor(x => x)
            .Must(x => (x.To.Date - x.From.Date).TotalDays < GetRevenueReportQuery.MaxDays)
            .WithMessage($"Izvještaj može obuhvatiti najviše {GetRevenueReportQuery.MaxDays} dana.")
            .When(x => x.To >= x.From);
    }
}
