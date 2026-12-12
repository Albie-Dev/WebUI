using LHA.Ddd.Application;
using LHA.Shared.Contracts.Identity;
using LHA.Shared.Contracts.Identity.Permissions;

namespace LHA.Identity.Application.Contracts;

/// <summary>
/// Application service for permission grant management.
/// </summary>
public interface IPermissionAppService : IApplicationService
{
    /// <summary>Gets all permissions for a provider (role or user) with grant status.</summary>
    Task<List<PermissionGrantDto>> GetAsync(GetPermissionListInput input, CancellationToken ct = default);

    /// <summary>Batch update permission grants for a provider.</summary>
    Task UpdateAsync(UpdatePermissionsInput input, CancellationToken ct = default);
}
