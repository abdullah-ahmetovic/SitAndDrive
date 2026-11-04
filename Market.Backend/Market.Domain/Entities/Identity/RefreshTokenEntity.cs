using Market.Domain.Common;
using Market.Domain.SitDrive.Entities;

namespace Market.Domain.Entities.Identity;

public sealed class RefreshTokenEntity : BaseEntity
{
    public string TokenHash { get; set; } = default!; // Only the hash is stored, never the plain token
    public DateTime ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public int PersonId { get; set; }
    public Person Person { get; set; } = default!;
    public string? Fingerprint { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}
