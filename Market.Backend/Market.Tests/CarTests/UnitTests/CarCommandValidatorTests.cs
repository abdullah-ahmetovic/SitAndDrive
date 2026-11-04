using FluentValidation;
using FluentValidation.TestHelper;
using Market.Application;
using Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;
using Market.Application.Modules.SitDrive.Cars.Commands.PatchCar;
using Market.Application.Modules.SitDrive.Cars.Commands.UpdateCar;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class CarCommandValidatorTests
{
    // A fixed date, so the year limit (2027) does not change when the calendar does.
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

    private readonly CreateCarCommandValidator _createValidator = new(Clock);
    private readonly UpdateCarCommandValidator _updateValidator = new(Clock);
    private readonly PatchCarCommandValidator _patchValidator = new(Clock);

    private static CreateCarCommand ValidCreate(
        int firmId = 1,
        string licensePlate = "E12-K-345",
        string vin = "WVWZZZ1KZFW000001",
        string color = "Black",
        CarTransmission transmission = CarTransmission.Manual,
        int year = 2020,
        double powerKw = 81,
        double fuelConsumption = 5.4,
        decimal dailyPrice = 85m) =>
        new(new CreateCarRequestDto
        {
            FirmId = firmId,
            ManufacturerId = 1,
            BranchId = 1,
            CarModelId = 1,
            LicensePlate = licensePlate,
            Vin = vin,
            Color = color,
            Transmission = transmission,
            Year = year,
            PowerKw = powerKw,
            FuelConsumption = fuelConsumption,
            DailyPrice = dailyPrice
        });

    private static UpdateCarCommand ValidUpdate(int id = 5001, int branchId = 1, string color = "Black") =>
        new(id, new UpdateCarRequestDto
        {
            ManufacturerId = 1,
            BranchId = branchId,
            CarModelId = 1,
            LicensePlate = "E12-K-345",
            Vin = "WVWZZZ1KZFW000001",
            Color = color,
            Year = 2020,
            PowerKw = 81,
            FuelConsumption = 5.4,
            DailyPrice = 85m
        });

    [Fact]
    public void Create_ValidCommand_HasNoErrors()
    {
        var result = _createValidator.TestValidate(ValidCreate());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankRequiredText_HasErrors(string blank)
    {
        var result = _createValidator.TestValidate(
            ValidCreate(licensePlate: blank, vin: blank, color: blank));

        result.ShouldHaveValidationErrorFor(x => x.Data.LicensePlate);
        result.ShouldHaveValidationErrorFor(x => x.Data.Vin);
        result.ShouldHaveValidationErrorFor(x => x.Data.Color);
    }

    [Fact]
    public void Create_TextAtMaxLength_HasNoErrors()
    {
        var result = _createValidator.TestValidate(ValidCreate(
            licensePlate: new string('A', Car.Constraints.LicensePlateMaxLength),
            vin: new string('A', Car.Constraints.VinMaxLength),
            color: new string('A', Car.Constraints.ColorMaxLength)));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Create_TextOverMaxLength_HasErrors()
    {
        var result = _createValidator.TestValidate(ValidCreate(
            licensePlate: new string('A', Car.Constraints.LicensePlateMaxLength + 1),
            vin: new string('A', Car.Constraints.VinMaxLength + 1),
            color: new string('A', Car.Constraints.ColorMaxLength + 1)));

        result.ShouldHaveValidationErrorFor(x => x.Data.LicensePlate);
        result.ShouldHaveValidationErrorFor(x => x.Data.Vin);
        result.ShouldHaveValidationErrorFor(x => x.Data.Color);
    }

    [Theory]
    [InlineData(1899, false)]
    [InlineData(1900, true)]
    [InlineData(2027, true)]
    [InlineData(2028, false)]
    public void Create_YearRange_IsChecked(int year, bool isValid)
    {
        var result = _createValidator.TestValidate(ValidCreate(year: year));

        Assert.Equal(isValid, !result.Errors.Any(e => e.PropertyName == "Data.Year"));
    }

    [Theory]
    [InlineData("85", true)]
    [InlineData("85.50", true)]
    [InlineData("85.500", true)] // a trailing zero does not change the stored value
    [InlineData("85.555", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    public void Create_DailyPrice_MatchesDatabasePrecision(string price, bool isValid)
    {
        var result = _createValidator.TestValidate(ValidCreate(
            dailyPrice: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(isValid, !result.Errors.Any(e => e.PropertyName == "Data.DailyPrice"));
    }

    [Fact]
    public void Create_InvalidNumbersAndEnum_HaveErrors()
    {
        var result = _createValidator.TestValidate(ValidCreate(
            firmId: 0,
            transmission: (CarTransmission)99,
            powerKw: 0,
            fuelConsumption: -0.1));

        result.ShouldHaveValidationErrorFor(x => x.Data.FirmId);
        result.ShouldHaveValidationErrorFor(x => x.Data.Transmission);
        result.ShouldHaveValidationErrorFor(x => x.Data.PowerKw);
        result.ShouldHaveValidationErrorFor(x => x.Data.FuelConsumption);
    }

    [Fact]
    public void Create_ZeroFuelConsumption_IsAllowedForElectricCars()
    {
        var result = _createValidator.TestValidate(ValidCreate(fuelConsumption: 0));

        result.ShouldNotHaveValidationErrorFor(x => x.Data.FuelConsumption);
    }

    [Fact]
    public void Update_ValidCommand_HasNoErrors()
    {
        var result = _updateValidator.TestValidate(ValidUpdate());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_InvalidIdsAndBlankColor_HaveErrors()
    {
        var result = _updateValidator.TestValidate(ValidUpdate(id: 0, branchId: 0, color: " "));

        result.ShouldHaveValidationErrorFor(x => x.Id);
        result.ShouldHaveValidationErrorFor(x => x.Data.BranchId);
        result.ShouldHaveValidationErrorFor(x => x.Data.Color);
    }

    [Fact]
    public void Patch_NoFieldsSent_HasNoErrors()
    {
        var result = _patchValidator.TestValidate(new PatchCarCommand(5001, new PatchCarRequestDto()));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Patch_OnlyValidFieldSent_HasNoErrors()
    {
        var result = _patchValidator.TestValidate(
            new PatchCarCommand(5001, new PatchCarRequestDto { DailyPrice = 99.90m }));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Patch_InvalidSentFields_HaveErrors()
    {
        var result = _patchValidator.TestValidate(new PatchCarCommand(0, new PatchCarRequestDto
        {
            BranchId = 0,
            LicensePlate = "   ",
            Vin = new string('A', Car.Constraints.VinMaxLength + 1),
            Status = (EntityStatus)99,
            Year = 1899,
            PowerKw = -1,
            FuelConsumption = -1,
            DailyPrice = 0m
        }));

        result.ShouldHaveValidationErrorFor(x => x.Id);
        result.ShouldHaveValidationErrorFor(x => x.Data.BranchId);
        result.ShouldHaveValidationErrorFor(x => x.Data.LicensePlate);
        result.ShouldHaveValidationErrorFor(x => x.Data.Vin);
        result.ShouldHaveValidationErrorFor(x => x.Data.Status);
        result.ShouldHaveValidationErrorFor(x => x.Data.Year);
        result.ShouldHaveValidationErrorFor(x => x.Data.PowerKw);
        result.ShouldHaveValidationErrorFor(x => x.Data.FuelConsumption);
        result.ShouldHaveValidationErrorFor(x => x.Data.DailyPrice);
    }

    [Fact]
    public async Task Pipeline_InvalidCommand_IsRejectedBeforeTheHandler()
    {
        // Uses the real registration. IAppDbContext is not registered, so reaching the
        // handler would fail with a different exception than the one expected here.
        var services = new ServiceCollection();
        services.AddApplication();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => mediator.Send(ValidCreate(licensePlate: "")));

        Assert.Contains(exception.Errors, e => e.PropertyName == "Data.LicensePlate");
    }
}
