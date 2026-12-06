using FluentValidation.TestHelper;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Reservations.Commands.CloseReservation;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class CloseReservationTests
{
    private const decimal DailyPrice = 80m;

    private static readonly DateTime Pickup = new(2030, 6, 10);
    private static readonly DateTimeOffset Now = new(2030, 6, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly FakeTimeProvider Clock = new(Now);

    private static DatabaseContext GetInMemoryDbContext(ReservationStatus status = ReservationStatus.Approved)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Manufacturers.Add(new Manufacturer { Id = 1, Name = "Volkswagen" });
        context.CarModels.Add(new CarModel { Id = 1, ManufacturerId = 1, Name = "Golf" });
        context.Cars.Add(new Car { Id = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = "SA-123", Vin = "B", Color = "C", DailyPrice = DailyPrice });
        context.People.Add(new Person { Id = 10, FirstName = "Amra", LastName = "Hodžić", Email = "amra@test.ba", PhoneNumber = "061", PasswordHash = "x" });
        context.Customers.Add(new Customer { Id = 1, PersonId = 10, DriverLicenseNumber = "DL-1" });
        context.Reservations.Add(new Reservation
        {
            Id = 1,
            FirmId = 7,
            CarId = 1,
            CustomerId = 1,
            PlannedPickupDate = Pickup,
            DaysCount = 5,
            DailyPrice = DailyPrice,
            Status = status
        });
        context.SaveChanges();

        return context;
    }

    private static Task<int> Close(DatabaseContext context, DateTime returned, decimal discount = 0m, int id = 1) =>
        new CloseReservationCommandHandler(context, Clock).Handle(
            new CloseReservationCommand(id, new CloseReservationRequestDto { ReturnedDate = returned, Discount = discount }),
            CancellationToken.None);

    [Fact]
    public async Task Close_CalculatesInvoiceAndCompletesReservation()
    {
        using var context = GetInMemoryDbContext();

        var invoiceId = await Close(context, Pickup.AddDays(5), discount: 20m);

        var invoice = await context.Invoices.SingleAsync(x => x.Id == invoiceId);
        Assert.Equal(1, invoice.ReservationId);
        Assert.Equal(7, invoice.FirmId);
        Assert.Equal(5, invoice.DaysUsed);
        Assert.Equal(400m, invoice.BasePrice);
        Assert.Equal(20m, invoice.Discount);
        Assert.Equal(380m, invoice.TotalPrice);
        Assert.Equal(Now.UtcDateTime, invoice.IssuedAt);
        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Completed, reservation.Status);
        Assert.Equal(Pickup.AddDays(5), reservation.ActualReturnDate);
    }

    [Fact]
    public async Task Close_SavesTheCarAndCustomerOnTheInvoice()
    {
        using var context = GetInMemoryDbContext();
        await Close(context, Pickup.AddDays(5));

        // A later change of the car does not change the issued invoice.
        (await context.Cars.SingleAsync()).LicensePlate = "SA-999";
        await context.SaveChangesAsync();

        var invoice = await context.Invoices.SingleAsync();
        Assert.Equal("Volkswagen Golf", invoice.CarName);
        Assert.Equal("SA-123", invoice.LicensePlate);
        Assert.Equal("Amra Hodžić", invoice.CustomerName);
    }

    [Theory]
    [InlineData(4, 4)] // one day before the booked end of 5 days
    [InlineData(3, 3)] // two days early
    [InlineData(1, 1)] // returned the day after pickup
    [InlineData(0, 1)] // returned on the pickup day still counts as 1 day
    public async Task Close_ReturnedEarly_PaysOnlyTheUsedDays(int daysAfterPickup, int billedDays)
    {
        using var context = GetInMemoryDbContext();

        await Close(context, Pickup.AddDays(daysAfterPickup));

        var invoice = await context.Invoices.SingleAsync();
        Assert.Equal(billedDays, invoice.DaysUsed);
        Assert.Equal(billedDays * DailyPrice, invoice.TotalPrice);
    }

    [Fact]
    public async Task Close_ReturnedLate_AddsTheExtraDays()
    {
        using var context = GetInMemoryDbContext();

        await Close(context, Pickup.AddDays(8));

        Assert.Equal(8, (await context.Invoices.SingleAsync()).DaysUsed);
        // The real return day is saved, not the planned one.
        Assert.Equal(Pickup.AddDays(8), (await context.Reservations.SingleAsync()).ActualReturnDate);
    }

    [Fact]
    public async Task Close_FullDiscount_GivesZeroTotal()
    {
        using var context = GetInMemoryDbContext();

        await Close(context, Pickup.AddDays(5), discount: 5 * DailyPrice);

        Assert.Equal(0m, (await context.Invoices.SingleAsync()).TotalPrice);
    }

    [Fact]
    public async Task Close_DiscountAboveBasePrice_ThrowsBusinessRule()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Close(context, Pickup.AddDays(5), discount: 400.01m));

        Assert.Empty(context.Invoices);
    }

    [Fact]
    public async Task Close_ReturnBeforePickup_ThrowsBusinessRule()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Close(context, Pickup.AddDays(-1)));
    }

    [Theory]
    [InlineData(ReservationStatus.Pending)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Completed)]
    public async Task Close_NotApprovedReservation_ThrowsConflict(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext(status);

        await Assert.ThrowsAsync<MarketConflictException>(() => Close(context, Pickup.AddDays(1)));
    }

    [Fact]
    public async Task Close_MissingReservation_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Close(context, Pickup, id: 999));
    }

    [Fact]
    public void Validator_ChecksDateAndDiscount()
    {
        var validator = new CloseReservationCommandValidator(Clock);

        CloseReservationCommand Command(DateTime returned, decimal discount) =>
            new(1, new CloseReservationRequestDto { ReturnedDate = returned, Discount = discount });

        validator.TestValidate(Command(Now.UtcDateTime.Date, 10.50m)).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(Command(Now.UtcDateTime.Date.AddDays(1), 0m)).ShouldHaveValidationErrorFor(x => x.Data.ReturnedDate);
        validator.TestValidate(Command(Pickup, -1m)).ShouldHaveValidationErrorFor(x => x.Data.Discount);
        validator.TestValidate(Command(Pickup, 1.555m)).ShouldHaveValidationErrorFor(x => x.Data.Discount);
    }

    [Fact]
    public async Task Close_UsesThePriceFromTheReservationNotTheCarsPriceToday()
    {
        using var context = GetInMemoryDbContext(ReservationStatus.Approved);
        var car = await context.Cars.SingleAsync();
        car.DailyPrice = 999m; // the admin raised the price after the customer had reserved
        await context.SaveChangesAsync();

        await Close(context, Pickup.AddDays(2));

        var invoice = await context.Invoices.SingleAsync();
        Assert.Equal(2 * DailyPrice, invoice.BasePrice);
    }
}
