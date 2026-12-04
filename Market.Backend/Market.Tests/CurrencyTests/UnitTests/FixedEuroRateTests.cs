using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.Finance.ExchangeRates.Commands.Create;
using Market.Application.Modules.Finance.ExchangeRates.Commands.Delete;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CurrencyTests.UnitTests;

public class FixedEuroRateTests
{
    /// <summary>InMemory database with the static seed, which has the fixed EUR rate 1.95583.</summary>
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated(); // applies HasData from StaticDataSeeder
        return context;
    }

    [Fact]
    public async Task NewEuroRate_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        var command = new CreateExchangeRateCommand { CurrencyCode = "eur", RateToBase = 2m, ValidFromUtc = new DateTime(2026, 12, 1) };

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            new CreateExchangeRateCommandHandler(context).Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task SeededEuroRate_CannotBeDeleted()
    {
        using var context = GetInMemoryDbContext();
        var euroRate = await context.ExchangeRates.SingleAsync(x => x.Currency!.Code == "EUR");

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            new DeleteExchangeRateCommandHandler(context).Handle(new DeleteExchangeRateCommand { Id = euroRate.Id }, CancellationToken.None));

        Assert.True(await context.ExchangeRates.AnyAsync(x => x.Id == euroRate.Id));
    }

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(-5, 1, 0)]
    [InlineData(3, 3, 20)]
    public void PageBelowOne_IsReadAsTheFirstPage(int page, int expectedPage, int expectedSkip)
    {
        var request = new PageRequest { Page = page, PageSize = 10 };

        Assert.Equal(expectedPage, request.Page);
        Assert.Equal(expectedSkip, request.SkipCount);
    }
}
