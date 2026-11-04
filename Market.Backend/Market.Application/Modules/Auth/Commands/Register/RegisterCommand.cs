namespace Market.Application.Modules.Auth.Commands.Register;

/// <summary>
/// Creates a customer account that can sign in and rent cars.
/// </summary>
public sealed class RegisterCommand : IRequest
{
    public string FirstName { get; init; } = default!;
    public string LastName { get; init; } = default!;
    public string Email { get; init; } = default!;
    public string Password { get; init; } = default!;
    public string PhoneNumber { get; init; } = default!;
    public DateTime DateOfBirth { get; init; }
    public string DriverLicenseNumber { get; init; } = default!;
}
