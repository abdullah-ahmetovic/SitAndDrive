namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetReservations;

public sealed class GetReservationsQueryValidator : AbstractValidator<GetReservationsQuery>
{
    public GetReservationsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.SortBy)
            .Must(column => GetReservationsQuery.SortColumns.Contains(column))
            .WithMessage("Kolona za sortiranje nije podržana.")
            .When(x => !string.IsNullOrEmpty(x.SortBy));
    }
}
