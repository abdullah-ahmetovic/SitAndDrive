using Market.Domain.SitDrive.Entities;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CommonTests;

public class DatabaseModelTests
{
    private static DatabaseContext Context() => new(
        new DbContextOptionsBuilder<DatabaseContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
        new FakeTimeProvider());

    [Theory]
    [InlineData(typeof(Person))]    // an account is switched off with IsEnabled
    [InlineData(typeof(Employee))]
    [InlineData(typeof(Company))]
    [InlineData(typeof(Branch))]
    [InlineData(typeof(Country))]
    public void OnlyCarsHaveAStatusColumn(Type entity)
    {
        using var context = Context();

        Assert.Null(context.Model.FindEntityType(entity)!.FindProperty("Status"));
        Assert.NotNull(context.Model.FindEntityType(typeof(Car))!.FindProperty("Status")); // active or not offered
    }

    [Theory]
    [InlineData(typeof(Car))]
    [InlineData(typeof(Customer))]
    [InlineData(typeof(Reservation))]
    [InlineData(typeof(Invoice))]
    public void VersionedRows_HaveAConcurrencyToken(Type entity)
    {
        using var context = Context();

        Assert.True(context.Model.FindEntityType(entity)!.FindProperty("Version")!.IsConcurrencyToken);
    }
}
