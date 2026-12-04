namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

public sealed class GetReservationsQueryValidator : AbstractValidator<GetReservationsQuery>
{
    public GetReservationsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("Pretraga može imati najviše 100 znakova.");

        RuleFor(x => x.PickupTo)
            .GreaterThanOrEqualTo(x => x.PickupFrom!.Value).WithMessage("Datum do ne može biti prije datuma od.")
            .When(x => x.PickupFrom.HasValue && x.PickupTo.HasValue);

        RuleFor(x => x.SortBy)
            .Must(column => GetReservationsQuery.SortColumns.Contains(column))
            .WithMessage("Kolona za sortiranje nije podržana.")
            .When(x => !string.IsNullOrEmpty(x.SortBy));
    }
}
