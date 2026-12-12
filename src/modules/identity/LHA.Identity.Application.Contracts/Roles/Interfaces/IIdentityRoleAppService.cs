using LHA.Ddd.Application;
using LHA.Shared.Contracts.Identity;
using LHA.Shared.Contracts.Identity.Roles;

namespace LHA.Identity.Application.Contracts;

/// <summary>
/// Application service for role management.
/// </summary>
public interface IIdentityRoleAppService
    : ICrudAppService<IdentityRoleDto, Guid, GetIdentityRolesInput, CreateIdentityRoleInput, UpdateIdentityRoleInput>
{
    /// <summary>Returns all roles (no paging).</summary>
    Task<List<IdentityRoleDto>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Activates a role.</summary>
    Task<IdentityRoleDto> ActivateAsync(Guid id, CancellationToken ct = default);

    /// <summary>Deactivates a role.</summary>
    Task<IdentityRoleDto> DeactivateAsync(Guid id, CancellationToken ct = default);
}
