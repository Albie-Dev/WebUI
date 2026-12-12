using LHA.Ddd.Application;
using LHA.Shared.Contracts.Identity;
using LHA.Shared.Contracts.Identity.Users;

namespace LHA.Identity.Application.Contracts;

/// <summary>
/// Application service for user management.
/// </summary>
public interface IIdentityUserAppService
    : ICrudAppService<IdentityUserDto, Guid, GetIdentityUsersInput, CreateIdentityUserInput, UpdateIdentityUserInput>
{
    /// <summary>Finds a user by user name.</summary>
    Task<IdentityUserDto?> FindByUserNameAsync(string userName, CancellationToken ct = default);

    /// <summary>Finds a user by email.</summary>
    Task<IdentityUserDto?> FindByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>Gets the list of roles assigned to a user.</summary>
    Task<List<IdentityRoleDto>> GetRolesAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Updates the roles assigned to a user.</summary>
    Task<IdentityUserDto> UpdateRolesAsync(Guid userId, List<Guid> roleIds, CancellationToken ct = default);

    /// <summary>Changes a user's password.</summary>
    Task ChangePasswordAsync(Guid userId, ChangePasswordInput input, CancellationToken ct = default);

    /// <summary>Activates a user.</summary>
    Task<IdentityUserDto> ActivateAsync(Guid id, CancellationToken ct = default);

    /// <summary>Deactivates a user.</summary>
    Task<IdentityUserDto> DeactivateAsync(Guid id, CancellationToken ct = default);
}
