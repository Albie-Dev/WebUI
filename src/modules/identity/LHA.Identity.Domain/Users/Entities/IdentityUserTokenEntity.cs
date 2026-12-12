using LHA.Ddd.Domain;
using LHA.Identity.Domain.Shared;
using LHA.MultiTenancy;

namespace LHA.Identity.Domain;

/// <summary>
/// Represents a token stored for a user (refresh token, authenticator key, etc.).
/// </summary>
public sealed class IdentityUserTokenEntity : Entity<Guid>, IMultiTenant
{
    public Guid UserId { get; private init; }
    public string LoginProvider { get; private init; } = null!;
    public string Name { get; private init; } = null!;
    public string Value { get; private set; } = null!;
    public long IssuedAtUnixSeconds { get; private set; }
    public DateTimeOffset? ExpirationTime { get; private set; }
    public Guid? TenantId { get; private init; }

    private IdentityUserTokenEntity() { }

    internal IdentityUserTokenEntity(
        Guid userId, string loginProvider, string name, string value,
        DateTimeOffset? expiresAt, Guid? tenantId, DateTimeOffset issuedAt)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        TenantId = tenantId;

        ArgumentException.ThrowIfNullOrWhiteSpace(loginProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        LoginProvider = loginProvider;
        Name = name;
        Value = value;
        IssuedAtUnixSeconds = issuedAt.ToUnixTimeSeconds();
        ExpirationTime = expiresAt;
    }

    /// <summary>Updates the token value and optional expiration.</summary>
    internal void SetValue(string value, DateTimeOffset? expiresAt, DateTimeOffset issuedAt)
    {
        Value = value;
        IssuedAtUnixSeconds = issuedAt.ToUnixTimeSeconds();
        ExpirationTime = expiresAt;
    }
}
