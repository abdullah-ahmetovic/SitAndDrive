namespace Market.Application.Modules.Auth.Queries.IsEmailAvailable;

/// <summary>
/// Checks whether an email can be used for a new account.
/// </summary>
public sealed record IsEmailAvailableQuery(string Email) : IRequest<bool>;
