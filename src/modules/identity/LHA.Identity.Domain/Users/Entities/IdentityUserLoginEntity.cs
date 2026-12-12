using LHA.Ddd.Domain;
using LHA.Identity.Domain.Shared;
using LHA.MultiTenancy;

namespace LHA.Identity.Domain;

/// <summary>
/// Represents an external login provider (OAuth / OpenID Connect) linked to a user.
/// </summary>
public sealed class IdentityUserLoginEntity : Entity<Guid>, IMultiTenant
{
    public Guid UserId { get; private init; }
    public string LoginProvider { get; private init; } = null!;
    public string ProviderKey { get; private init; } = null!;
    public string? ProviderDisplayName { get; private set; }
    public Guid? TenantId { get; private init; }

    private IdentityUserLoginEntity() { }

    internal IdentityUserLoginEntity(
        Guid userId, string loginProvider, string providerKey,
        string? providerDisplayName, Guid? tenantId)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        TenantId = tenantId;

        ArgumentException.ThrowIfNullOrWhiteSpace(loginProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerKey);

        LoginProvider = loginProvider;
        ProviderKey = providerKey;
        ProviderDisplayName = providerDisplayName;
    }
}
