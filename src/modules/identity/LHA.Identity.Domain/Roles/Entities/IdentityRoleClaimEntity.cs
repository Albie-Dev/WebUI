using LHA.Core;
using LHA.Ddd.Domain;
using LHA.Identity.Domain.Shared;
using LHA.MultiTenancy;

namespace LHA.Identity.Domain;

/// <summary>
/// Represents a claim associated with a role.
/// </summary>
public sealed class IdentityRoleClaimEntity : Entity<Guid>, IMultiTenant
{
    public Guid RoleId { get; private init; }
    public string ClaimType { get; private set; } = null!;
    public string ClaimValue { get; private set; } = null!;
    public Guid? TenantId { get; private init; }

    private IdentityRoleClaimEntity() { }

    internal IdentityRoleClaimEntity(Guid roleId, string claimType, string claimValue, Guid? tenantId)
    {
        Id = Guid.CreateVersion7();
        RoleId = roleId;
        TenantId = tenantId;
        ClaimType = claimType;
        ClaimValue = claimValue;
    }
}
