using LHA.Ddd.Application;
using LHA.Shared.Contracts.Identity;
using LHA.Shared.Contracts.Identity.Auth;
using LHA.Shared.Contracts.Identity.Users;

namespace LHA.Identity.Application.Contracts;

/// <summary>
/// Application service for authentication (login, register, refresh, current user).
/// </summary>
public interface IAuthAppService : IApplicationService
{
    /// <summary>Authenticates a user and returns JWT tokens.</summary>
    Task<AuthResultDto> LoginAsync(LoginInput input, CancellationToken ct = default);

    /// <summary>Registers a new user account.</summary>
    Task<IdentityUserDto> RegisterAsync(CreateIdentityUserInput input, CancellationToken ct = default);

    /// <summary>Registers a new tenant and its initial admin user.</summary>
    Task<AuthResultDto> RegisterTenantAsync(RegisterTenantInput input, CancellationToken ct = default);

    /// <summary>Refreshes an access token using a refresh token.</summary>
    Task<AuthResultDto> RefreshTokenAsync(RefreshTokenInput input, CancellationToken ct = default);

    /// <summary>Gets the current authenticated user's profile.</summary>
    Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}
