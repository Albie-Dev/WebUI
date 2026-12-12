using LHA.Ddd.Domain;
using LHA.Identity.Domain.Shared;
using LHA.MultiTenancy;

namespace LHA.Identity.Domain;

/// <summary>
/// Represents a user–role assignment (many-to-many join entity).
/// </summary>
public sealed class IdentityUserRoleEntity : Entity<Guid>, IMultiTenant
{
    public Guid UserId { get; private init; }
    public Guid RoleId { get; private init; }
    public Guid? TenantId { get; private init; }

    private IdentityUserRoleEntity() { }

    internal IdentityUserRoleEntity(Guid userId, Guid roleId, Guid? tenantId)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        RoleId = roleId;
        TenantId = tenantId;
    }
}
