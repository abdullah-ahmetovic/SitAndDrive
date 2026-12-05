namespace Market.Application.Modules.Auth.Commands.Login;

public sealed class LoginCommandHandler(
    IAppDbContext ctx,
    IJwtTokenService jwt,
    IPasswordHasher<Person> hasher)
    : IRequestHandler<LoginCommand, LoginCommandDto>
{
    // The same message for an unknown email and a wrong password,
    // so the response does not reveal which emails exist.
    private const string InvalidCredentialsMessage = "Pogrešan email ili lozinka.";

    public async Task<LoginCommandDto> Handle(LoginCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var person = await ctx.People
            .FirstOrDefaultAsync(x => x.Email.ToLower() == email && x.IsEnabled && !x.IsDeleted, ct)
            ?? throw new MarketUnauthorizedException(InvalidCredentialsMessage);

        var verify = hasher.VerifyHashedPassword(person, person.PasswordHash, request.Password);
        if (verify == PasswordVerificationResult.Failed)
            throw new MarketUnauthorizedException(InvalidCredentialsMessage);

        var tokens = jwt.IssueTokens(person);

        ctx.RefreshTokens.Add(new RefreshTokenEntity
        {
            TokenHash = tokens.RefreshTokenHash,
            ExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc,
            PersonId = person.Id,
            Fingerprint = request.Fingerprint
        });

        await ctx.SaveChangesAsync(ct);

        return new LoginCommandDto
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshTokenRaw,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            RefreshTokenExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc,
            Email = person.Email,
            FullName = $"{person.FirstName} {person.LastName}",
            Role = person.Role.ToString()
        };
    }
}
