namespace Market.Application.Common.Exceptions;

/// <summary>
/// The request is not signed in or its credentials are wrong (wrong email or password, invalid refresh token).
/// The API answers 401 Unauthorized, unlike a conflict (409), which means the data clash, e.g. a duplicate email.
/// </summary>
public sealed class MarketUnauthorizedException : Exception
{
    public MarketUnauthorizedException(string message) : base(message) { }
}
