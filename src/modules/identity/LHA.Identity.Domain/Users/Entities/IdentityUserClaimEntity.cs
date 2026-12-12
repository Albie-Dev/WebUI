using LHA.Ddd.Domain;
using LHA.Identity.Domain.Shared;
using LHA.MultiTenancy;

namespace LHA.Identity.Domain;

/// <summary>
/// Represents a claim associated with a user.
/// </summary>
public sealed class IdentityUserClaimEntity : Entity<Guid>, IMultiTenant
{
    public Guid UserId { get; private init; }
    public string ClaimType { get; private set; } = null!;
    public string ClaimValue { get; private set; } = null!;
    public Guid? TenantId { get; private init; }

    private IdentityUserClaimEntity() { }

    internal IdentityUserClaimEntity(Guid userId, string claimType, string claimValue, Guid? tenantId)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        TenantId = tenantId;

        ArgumentException.ThrowIfNullOrWhiteSpace(claimType);
        if (claimType.Length > IdentityClaimConsts.MaxClaimTypeLength)
            throw new ArgumentException($"Claim type must not exceed {IdentityClaimConsts.MaxClaimTypeLength} characters.");

        ClaimType = claimType;
        ClaimValue = claimValue;
    }
}
