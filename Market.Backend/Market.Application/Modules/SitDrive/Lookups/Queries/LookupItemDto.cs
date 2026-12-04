namespace Market.Application.Modules.SitDrive.Lookups.Queries;

/// <summary>One option of a select list (branch, manufacturer).</summary>
public sealed record LookupItemDto(int Id, string Name);

/// <summary>A car model option; the form shows only the models of the chosen manufacturer.</summary>
public sealed record CarModelLookupDto(int Id, string Name, int ManufacturerId);
