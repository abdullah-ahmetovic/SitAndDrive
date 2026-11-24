using Market.Domain.Entities.Finance;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.AspNetCore.Identity;

namespace Market.Infrastructure.Database.Seeders;

/// <summary>
/// Creates test users for all roles when the application starts.
/// Passwords are hashed here because a hash cannot be stored in static migration data.
/// </summary>
public static class DynamicDataSeeder
{
    private const int FirmId = 1001;
    private const int BranchId = 2001;
    private const int CountryId = 6001;

    public static async Task SeedAsync(DatabaseContext context, IPasswordHasher<Person> hasher)
    {
        if (!await context.People.AnyAsync(x => x.Email == "admin@sitdrive.ba"))
        {
            var admin = CreatePerson(hasher, "Admin", "User", "admin@sitdrive.ba", "Admin123!", UserRole.Admin);
            admin.Employee = new Employee
            {
                FirmId = FirmId,
                BranchId = BranchId,
                NationalIdNumber = "0101990170001",
                Status = EntityStatus.Active
            };
            context.People.Add(admin);
        }

        if (!await context.People.AnyAsync(x => x.Email == "customer@sitdrive.ba"))
        {
            var customer = CreatePerson(hasher, "Test", "Customer", "customer@sitdrive.ba", "Customer123!", UserRole.Customer);
            customer.Customer = new Customer
            {
                FirmId = FirmId,
                CountryId = CountryId,
                DriverLicenseNumber = "DL-1000001",
                AccountCreatedAt = DateTime.UtcNow
            };
            context.People.Add(customer);
        }

        await context.SaveChangesAsync();

        await SeedExchangeRatesAsync(context);
    }

    /// <summary>
    /// Približni kursevi za USD, CHF, GBP i RSD na četiri datuma u 2026, da konverzija radi odmah nakon pokretanja.
    /// Valute i fiksni kurs EUR (1,95583) dolaze iz migracije (StaticDataSeeder).
    /// Nisu stvarni kursevi: u produkciji ih unosi administrator ili se preuzimaju preko ExchangeRates:Provider.
    /// </summary>
    private static async Task SeedExchangeRatesAsync(DatabaseContext context)
    {
        const string source = "Seed (približno)";

        if (await context.ExchangeRates.AnyAsync(r => r.Source == source))
            return;

        // KM za 1 jedinicu valute, redom za 01.01, 01.04, 01.07. i 01.10.2026.
        var approximateRates = new Dictionary<string, decimal[]>
        {
            ["USD"] = [1.6650m, 1.6800m, 1.6600m, 1.6750m],
            ["CHF"] = [2.0900m, 2.1000m, 2.0850m, 2.0950m],
            ["GBP"] = [2.2400m, 2.2550m, 2.2300m, 2.2450m],
            ["RSD"] = [0.016690m, 0.016685m, 0.016692m, 0.016688m]
        };

        DateTime[] validFromDates =
        [
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
        ];

        var codes = approximateRates.Keys.ToList();
        var currencyIdsByCode = await context.Currencies
            .Where(c => codes.Contains(c.Code))
            .ToDictionaryAsync(c => c.Code, c => c.Id);

        var rates = new List<ExchangeRateEntity>();
        foreach (var (code, values) in approximateRates)
        {
            if (!currencyIdsByCode.TryGetValue(code, out var currencyId))
                continue;

            for (var i = 0; i < validFromDates.Length; i++)
            {
                rates.Add(new ExchangeRateEntity
                {
                    CurrencyId = currencyId,
                    RateToBase = values[i],
                    ValidFromUtc = validFromDates[i],
                    Source = source,
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
        }

        context.ExchangeRates.AddRange(rates);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {rates.Count} approximate exchange rates added.");
    }

    private static Person CreatePerson(
        IPasswordHasher<Person> hasher,
        string firstName,
        string lastName,
        string email,
        string password,
        UserRole role)
    {
        var person = new Person
        {
            FirmId = FirmId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PhoneNumber = "+38761000000",
            DateOfBirth = new DateTime(1990, 1, 1),
            Status = EntityStatus.Active,
            Role = role,
            IsEnabled = true
        };

        person.PasswordHash = hasher.HashPassword(person, password);
        return person;
    }
}
