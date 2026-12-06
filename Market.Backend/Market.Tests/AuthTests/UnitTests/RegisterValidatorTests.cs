using FluentValidation.TestHelper;
using Market.Application.Modules.Auth.Commands.Register;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.AuthTests.UnitTests;

public class RegisterValidatorTests
{
    private readonly RegisterCommandValidator _validator =
        new(new FakeTimeProvider(new DateTimeOffset(2030, 6, 20, 9, 0, 0, TimeSpan.Zero)));

    private static RegisterCommand Command(DateTime dateOfBirth) => new()
    {
        FirstName = "Amra",
        LastName = "Hodžić",
        Email = "amra@test.ba",
        Password = "Lozinka123!",
        PhoneNumber = "061111222",
        DriverLicenseNumber = "B-123",
        DateOfBirth = dateOfBirth
    };

    [Fact]
    public void MissingDateOfBirth_IsRequired()
    {
        // A date that was not sent is DateTime.MinValue.
        var result = _validator.TestValidate(Command(default));

        result.ShouldHaveValidationErrorFor(x => x.DateOfBirth).WithErrorMessage("Datum rođenja je obavezan.");
    }

    [Theory]
    [InlineData("1925-01-01", false)] // more than 100 years
    [InlineData("1990-05-10", true)]
    [InlineData("2012-06-20", true)]  // exactly 18 today
    [InlineData("2012-06-21", false)] // 18 only tomorrow
    public void DateOfBirth_MustBeBetween18And100Years(string date, bool valid)
    {
        var result = _validator.TestValidate(Command(DateTime.Parse(date)));

        Assert.Equal(valid, !result.Errors.Any(x => x.PropertyName == nameof(RegisterCommand.DateOfBirth)));
    }
}
