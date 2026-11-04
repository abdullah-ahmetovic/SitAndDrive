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
