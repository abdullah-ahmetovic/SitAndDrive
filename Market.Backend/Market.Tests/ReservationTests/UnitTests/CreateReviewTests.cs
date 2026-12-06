using FluentValidation.TestHelper;
using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCarById;
using Market.Application.Modules.SitDrive.Cars.Queries.GetCars;
using Market.Application.Modules.SitDrive.Reservations.Commands.CreateReview;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.ReservationTests.UnitTests;

public class CreateReviewTests
{
    private const int OwnerPersonId = 10;
    private const int OtherPersonId = 11;
    private const int CarId = 1;

    private sealed class FakeCurrentUser(int? userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsAdmin => false;
    }

    private static DatabaseContext GetInMemoryDbContext(ReservationStatus status = ReservationStatus.Completed)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new database
            .Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());

        context.Customers.AddRange(
            new Customer { Id = 1, PersonId = OwnerPersonId, DriverLicenseNumber = "DL-1" },
            new Customer { Id = 2, PersonId = OtherPersonId, DriverLicenseNumber = "DL-2" });
        context.Cars.Add(new Car
        {
            Id = CarId,
            LicensePlate = "A",
            Vin = "B",
            Color = "C",
            Manufacturer = new Manufacturer { Name = "VW" },
            CarModel = new CarModel { Name = "Golf" },
            Branch = new Branch { Name = "Sarajevo", Address = "A", Email = "b@test.ba", PhoneNumber = "1" }
        });
        context.Reservations.AddRange(
            new Reservation { Id = 1, FirmId = 7, CarId = CarId, CustomerId = 1, DaysCount = 3, Status = status },
            new Reservation { Id = 2, FirmId = 7, CarId = CarId, CustomerId = 1, DaysCount = 3, Status = status });
        context.SaveChanges();

        return context;
    }

    private static Task<int> Review(
        DatabaseContext context,
        int rating = 5,
        string? comment = "Great car",
        int reservationId = 1,
        int? userId = OwnerPersonId) =>
        new CreateReviewCommandHandler(context, new FakeCurrentUser(userId)).Handle(
            new CreateReviewCommand(reservationId, new CreateReviewRequestDto { Rating = rating, Comment = comment }),
            CancellationToken.None);

    [Fact]
    public async Task Review_CompletedRental_SavesTheReview()
    {
        using var context = GetInMemoryDbContext();

        var id = await Review(context, rating: 4, comment: "  Clean car  ");

        var review = await context.CarReviews.SingleAsync(x => x.Id == id);
        Assert.Equal(1, review.ReservationId);
        Assert.Equal(7, review.FirmId);
        Assert.Equal(4, review.Rating);
        Assert.Equal("Clean car", review.Comment);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Review_WithoutComment_SavesNull(string? comment)
    {
        using var context = GetInMemoryDbContext();

        await Review(context, comment: comment);

        Assert.Null((await context.CarReviews.SingleAsync()).Comment);
    }

    [Fact]
    public async Task Review_SecondTime_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        await Review(context);

        await Assert.ThrowsAsync<MarketConflictException>(() => Review(context));

        Assert.Equal(1, await context.CarReviews.CountAsync());
    }

    [Theory]
    [InlineData(ReservationStatus.Pending)]
    [InlineData(ReservationStatus.Approved)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Cancelled)]
    public async Task Review_NotCompletedRental_ThrowsConflict(ReservationStatus status)
    {
        using var context = GetInMemoryDbContext(status);

        await Assert.ThrowsAsync<MarketConflictException>(() => Review(context));
    }

    [Fact]
    public async Task Review_ReservationOfAnotherCustomer_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => Review(context, userId: OtherPersonId));
    }

    [Fact]
    public async Task CarQueries_ShowAverageRatingAndCount()
    {
        using var context = GetInMemoryDbContext();
        await Review(context, rating: 5, reservationId: 1);
        await Review(context, rating: 2, reservationId: 2);

        var details = await new GetCarByIdQueryHandler(context, TestUser.Guest)
            .Handle(new GetCarByIdQuery(CarId), CancellationToken.None);
        var list = await new GetCarsQueryHandler(context, TestUser.Guest, TimeProvider.System).Handle(
            new GetCarsQuery(new PageRequest(), null, null, null, null, null, null, null),
            CancellationToken.None);

        Assert.Equal(3.5, details!.AverageRating);
        Assert.Equal(2, details.ReviewCount);
        Assert.Equal(3.5, Assert.Single(list.Items).AverageRating);
    }

    [Fact]
    public async Task CarQueries_NoReviews_ShowNoRating()
    {
        using var context = GetInMemoryDbContext();

        var details = await new GetCarByIdQueryHandler(context, TestUser.Guest)
            .Handle(new GetCarByIdQuery(CarId), CancellationToken.None);

        Assert.Null(details!.AverageRating);
        Assert.Equal(0, details.ReviewCount);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Validator_RatingRange_IsChecked(int rating, bool isValid)
    {
        var result = new CreateReviewCommandValidator().TestValidate(
            new CreateReviewCommand(1, new CreateReviewRequestDto { Rating = rating }));

        Assert.Equal(isValid, !result.Errors.Any());
    }

    [Fact]
    public void Validator_LongComment_HasError()
    {
        var result = new CreateReviewCommandValidator().TestValidate(new CreateReviewCommand(1, new CreateReviewRequestDto
        {
            Rating = 5,
            Comment = new string('a', CarReview.Constraints.CommentMaxLength + 1)
        }));

        result.ShouldHaveValidationErrorFor(x => x.Data.Comment);
    }
}
