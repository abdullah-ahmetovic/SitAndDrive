namespace Market.Application.Modules.Auth.Commands.Login;

/// <summary>
/// Tokens and basic user data that the client receives after a successful login.
/// </summary>
public sealed class LoginCommandDto
{
    public string AccessToken { get; set; } = default!;
    public string RefreshToken { get; set; } = default!;
    public DateTime AccessTokenExpiresAtUtc { get; set; }
    public DateTime RefreshTokenExpiresAtUtc { get; set; }
    public string Email { get; set; } = default!;
    public string FullName { get; set; } = default!;
    public string Role { get; set; } = default!;
}
