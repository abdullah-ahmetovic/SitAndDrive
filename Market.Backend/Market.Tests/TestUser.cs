using Market.Application.Abstractions;

namespace Market.Tests;

/// <summary>The signed-in user for handler unit tests: a guest, a customer or an administrator.</summary>
internal sealed class TestUser(int? userId = null, bool isAdmin = false) : IAppCurrentUser
{
    public static readonly TestUser Guest = new();
    public static readonly TestUser Admin = new(1, isAdmin: true);

    public int? UserId => userId;
    public string? Email => null;
    public bool IsAuthenticated => userId.HasValue;
    public bool IsAdmin => isAdmin;
}
