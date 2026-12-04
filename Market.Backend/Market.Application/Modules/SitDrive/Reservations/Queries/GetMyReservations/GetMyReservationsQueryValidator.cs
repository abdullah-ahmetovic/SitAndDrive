namespace Market.Application.Modules.SitDrive.Reservations.Queries.GetMyReservations;

public sealed class GetMyReservationsQueryValidator : AbstractValidator<GetMyReservationsQuery>
{
    public GetMyReservationsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}
