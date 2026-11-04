using Market.Domain.Common;

namespace Market.Domain.SitDrive.Entities;

/// <summary>
/// Business rules of a rental company that the admin can change without a new release.
/// </summary>
public sealed class ApplicationSettings : BaseEntity, ITenant
{
    public int FirmId { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = default!;

    public int MinRentalDays { get; set; }
    public int MaxRentalDays { get; set; }
    public int CancellationHoursBeforePickup { get; set; }

    /// <summary>Taken at the counter at pickup. The app records no deposit payment.</summary>
    public decimal DepositAmount { get; set; }
}
