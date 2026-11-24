namespace Market.Application.Modules.SitDrive.Settings.Commands.UpdateSettings;

public sealed class UpdateSettingsCommand : IRequest
{
    public string CompanyName { get; init; } = default!;
    public string Address { get; init; } = default!;
    public string Email { get; init; } = default!;
    public string PhoneNumber { get; init; } = default!;
    public int MinRentalDays { get; init; }
    public int MaxRentalDays { get; init; }
    public int CancellationHoursBeforePickup { get; init; }
    public decimal DepositAmount { get; init; }
}
