namespace Market.Application.Modules.Auth.Commands.Register;

public sealed class RegisterCommandHandler(
    IAppDbContext ctx,
    IPasswordHasher<Person> hasher,
    TimeProvider timeProvider)
    : IRequestHandler<RegisterCommand>
{
    public async Task Handle(RegisterCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var license = request.DriverLicenseNumber.Trim();

        if (await ctx.People.AnyAsync(x => x.Email.ToLower() == email, ct))
            throw new MarketConflictException("Račun s ovim emailom već postoji.");

        if (await ctx.Customers.AnyAsync(x => x.DriverLicenseNumber == license, ct))
            throw new MarketConflictException("Račun s ovim brojem vozačke dozvole već postoji.");

        var firmId = await ctx.Companies.Select(x => x.Id).FirstAsync(ct);
        var countryId = await ctx.Countries.Select(x => x.Id).FirstAsync(ct);

        var person = new Person
        {
            FirmId = firmId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            DateOfBirth = request.DateOfBirth.Date,
            Status = EntityStatus.Active,
            Role = UserRole.Customer,
            IsEnabled = true,
            Customer = new Customer
            {
                FirmId = firmId,
                CountryId = countryId,
                DriverLicenseNumber = license,
                AccountCreatedAt = timeProvider.GetUtcNow().UtcDateTime
            }
        };

        person.PasswordHash = hasher.HashPassword(person, request.Password);

        ctx.People.Add(person);
        await ctx.SaveChangesAsync(ct);
    }
}
