using LHA.Auditing;
using LHA.Core;
using LHA.Ddd.Application;
using LHA.EventBus;
using LHA.Identity.Application.Contracts;
using LHA.Identity.Domain;
using LHA.Ddd.Domain;
using LHA.Shared.Domain.Identity;
using LHA.MultiTenancy;
using LHA.UnitOfWork;
using Microsoft.Extensions.Localization;
using LHA.Identity.Domain.Shared.Localization;
using LHA.Core.Users;
using LHA.Shared.Contracts.Security;

namespace LHA.Identity.Application;

/// <summary>
/// Application service for authentication: login, register, refresh, current user.
/// </summary>
public sealed class AuthAppService : ApplicationService, IAuthAppService
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;
    private readonly ILookupNormalizer _lookupNormalizer;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IUnitOfWorkManager _uowManager;
    private readonly IEventBus _eventBus;
    private readonly IIdentitySecurityLogRepository _securityLogRepository;
    private readonly IClientInfoProvider _clientInfoProvider;
    private readonly IUserTenantLookupService _userTenantLookupService;
    private readonly IPermissionStore _permissionStore;
    private readonly ITenantManagerBridge _tenantManagerBridge;
    private readonly ICurrentTenant _currentTenant;
    private readonly IStringLocalizer<IdentityResource> L;
    private readonly IUserTenantIndexRepository _userTenantIndexRepository;
    private readonly ISecurityVersionManager _securityVersionManager;
    private readonly TimeProvider _timeProvider;
    

    public const string SystemSuperAdminRole = CurrentUserDefaults.SystemSuperAdminRoleName;
    public const string TenantAdminRole = CurrentUserDefaults.TenantAdminRoleName;

    public AuthAppService(
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IPermissionGrantRepository permissionGrantRepository,
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        ILookupNormalizer lookupNormalizer,
        JwtTokenService jwtTokenService,
        IUnitOfWorkManager uowManager,
        IEventBus eventBus,
        IIdentitySecurityLogRepository securityLogRepository,
        IClientInfoProvider clientInfoProvider,
        IUserTenantLookupService userTenantLookupService,
        IPermissionStore permissionStore,
        ITenantManagerBridge tenantManagerBridge,
        ICurrentTenant currentTenant,
        IStringLocalizer<IdentityResource> l,
        IUserTenantIndexRepository userTenantIndexRepository,
        ISecurityVersionManager securityVersionManager,
        TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _permissionGrantRepository = permissionGrantRepository;
        _userManager = userManager;
        _roleManager = roleManager;
        _lookupNormalizer = lookupNormalizer;
        _jwtTokenService = jwtTokenService;
        _uowManager = uowManager;
        _eventBus = eventBus;
        _securityLogRepository = securityLogRepository;
        _clientInfoProvider = clientInfoProvider;
        _userTenantLookupService = userTenantLookupService;
        _permissionStore = permissionStore;
        _tenantManagerBridge = tenantManagerBridge;
        _currentTenant = currentTenant;
        _userTenantIndexRepository = userTenantIndexRepository;
        _securityVersionManager = securityVersionManager;
        _timeProvider = timeProvider;
        L = l;
    }

    /// <inheritdoc />
    public async Task<AuthResultDto> LoginAsync(LoginInput input,
        CancellationToken ct = default)
    {
        if (!_currentTenant.Id.HasValue)
        {
            (Guid UserId, Guid? TenantId)? userTenantIndex = null;
            using (_currentTenant.Change(null, null))
            {
                var normalizedInput = _lookupNormalizer.NormalizeName(input.UserNameOrEmail);
                userTenantIndex = await _userTenantIndexRepository.FindUserAndTenantAsync(normalizedInput, ct);
                if (userTenantIndex is null)
                {
                    throw new BusinessException(L["Identity_Auth_UserNotFound_Error_Message_Entry"]);
                }
            }
            _currentTenant.Change(userTenantIndex.Value.TenantId);
        }

        await using var uow = _uowManager.Begin(
            new UnitOfWorkOptions { IsTransactional = true });

        // Find user by email or username
        var user = await FindUserByLoginAsync(input.UserNameOrEmail, ct);

        if (user is null)
        {
            await RecordSecurityLogAsync("Login", IdentitySecurityLogActionConsts.LoginFailed,
                null, input.UserNameOrEmail, ct);

            await _eventBus.PublishAsync(new LoginFailedEto(
                input.UserNameOrEmail, "InvalidUserNameOrEmail")
            {
                TenantId = null,
                OccurredTimeUtc = _timeProvider.GetUtcNow(),
                Version = 1
            }, ct);

            throw new ValidationException("userNameOrEmail", L["Identity_Auth_InvalidUserNameOrEmail_Error_Message_Entry"]);
        }

        // Check status
        if (user.Status != CMasterStatus.Active)
        {
            await RecordSecurityLogAsync("Login", IdentitySecurityLogActionConsts.LoginNotAllowed,
                user.Id, user.UserName, ct);

            throw new UnauthorizedAccessException(L["Identity_Auth_UserAccountNotActive_Error_Message_Entry"]);
        }

        // Check lockout
        if (user.IsLockedOutAt(_timeProvider.GetUtcNow()))
        {
            await RecordSecurityLogAsync("Login", IdentitySecurityLogActionConsts.LoginLockedout,
                user.Id, user.UserName, ct);

            throw new UnauthorizedAccessException(L["Identity_Auth_UserAccountLockedUntil_Error_Message_Entry", user.LockoutEnd?.ToString("O") ?? string.Empty]);
        }

        // Verify password
        if (!_userManager.VerifyPassword(user, input.Password))
        {
            user.IncrementAccessFailedCount();
            await _userRepository.UpdateAsync(user);
            await uow.CompleteAsync();

            await _eventBus.PublishAsync(new LoginFailedEto(
                input.UserNameOrEmail, "InvalidPassword")
            {
                TenantId = user.TenantId,
                OccurredTimeUtc = _timeProvider.GetUtcNow(),
                Version = 1
            }, ct);

            throw new ValidationException("password", L["Identity_Auth_InvalidPassword_Error_Message_Entry"]);
        }

        // Success — reset failed count
        user.ResetAccessFailedCount();

        // 1. Determine target tenant. Prioritize the user's own tenant if none specified in request.
        var targetTenantId = _currentTenant.Id ?? user.TenantId;

        // 2. Fetch roles for the target tenant
        var (roleIds, roleNames) = await GetRolesAsync(user, targetTenantId, ct);

        // 3. System Super Admin: login directly with all permissions (Host only)
        if (roleNames.Contains(SystemSuperAdminRole) && user.TenantId == null)
        {
            var allPermissions = await _permissionStore.GetAllPermissionsAsync(ct);
            var accessToken = _jwtTokenService.GenerateAccessToken(
                user.Id, user.UserName, user.Email, user.TenantId, roleNames, allPermissions);
            var refreshToken = JwtTokenService.GenerateRefreshToken();
            var refreshExpiry = _jwtTokenService.GetRefreshTokenExpiration();

            user.SetToken(JwtTokenService.RefreshTokenProvider, JwtTokenService.RefreshTokenName,
                refreshToken, refreshExpiry, _timeProvider.GetUtcNow());

            await _userRepository.UpdateAsync(user);
            await RecordSecurityLogAsync("Login", IdentitySecurityLogActionConsts.LoginSucceeded,
                user.Id, user.UserName, ct);
            await _eventBus.PublishAsync(new LoginSucceededEto(
                user.Id, user.UserName)
            {
                TenantId = user.TenantId,
                OccurredTimeUtc = _timeProvider.GetUtcNow(),
                Version = 1
            }, ct);

            await uow.CompleteAsync();

            return new AuthResultDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresIn = _jwtTokenService.AccessTokenExpiresInSeconds,
            };
        }

        // 4. Tenant Admin & Tenant Selection logic
        if (_currentTenant.Id == null && roleNames.Contains(TenantAdminRole))
        {
            var userTenants = await GetUserTenantsAsync(user, ct);
            // If user belongs to multiple tenants and hasn't selected one yet via context (header/host), return the list
            if (userTenants.Count > 1)
            {
                await uow.CompleteAsync();
                return new AuthResultDto
                {
                    RequiresTenantSelection = true,
                    Tenants = userTenants
                };
            }

            // If user only has one tenant, we should probably redirect/re-login for that tenant if context is Host
            if (userTenants.Count == 1 && userTenants[0].Id != targetTenantId)
            {
                targetTenantId = userTenants[0].Id;
                (roleIds, roleNames) = await GetRolesAsync(user, targetTenantId, ct);
            }
        }
        else if (_currentTenant.Id != null)
        {
            // Validate user actually has access to the current tenant resolved from context.
            // A user has access if they are owned by this tenant OR have a role assigned in this tenant.
            var hasAccess = (user.TenantId == _currentTenant.Id) || user.Roles.Any(r => r.TenantId == _currentTenant.Id);
            if (!hasAccess)
            {
                throw new UnauthorizedAccessException(L["Identity_Auth_UserNoAccessTenant_Error_Message_Entry", _currentTenant.Id.ToString() ?? string.Empty]);
            }
        }

        // 5. Finalize login for the selected/default tenant
        var permissions = await ResolvePermissionsAsync(user.Id, roleIds, targetTenantId, ct);
        var accessTokenFinal = _jwtTokenService.GenerateAccessToken(
            user.Id, user.UserName, user.Email, targetTenantId, roleNames, permissions);
        var refreshTokenFinal = JwtTokenService.GenerateRefreshToken();
        var refreshExpiryFinal = _jwtTokenService.GetRefreshTokenExpiration();

        user.SetToken(JwtTokenService.RefreshTokenProvider, JwtTokenService.RefreshTokenName,
            refreshTokenFinal, refreshExpiryFinal, _timeProvider.GetUtcNow());

        await _userRepository.UpdateAsync(user);

        await RecordSecurityLogAsync("Login", IdentitySecurityLogActionConsts.LoginSucceeded,
            user.Id, user.UserName, ct);
        await _eventBus.PublishAsync(new LoginSucceededEto(
            user.Id, user.UserName)
        {
            TenantId = targetTenantId,
            OccurredTimeUtc = _timeProvider.GetUtcNow(),
        }, ct);

        await uow.CompleteAsync();

        return new AuthResultDto
        {
            AccessToken = accessTokenFinal,
            RefreshToken = refreshTokenFinal,
            ExpiresIn = _jwtTokenService.AccessTokenExpiresInSeconds,
        };
    }

    /// <inheritdoc />
    public async Task<AuthResultDto> RegisterTenantAsync(RegisterTenantInput input, CancellationToken ct = default)
    {
        // 1. Create Tenant (via Bridge)
        var tenantId = await _tenantManagerBridge.CreateTenantAsync(input.TenantName, input.DatabaseStyle, ct);

        var outerUow = _uowManager.Current;
        if (outerUow is not null)
        {
            await outerUow.SaveChangesAsync(ct);
        }

        var normalizedRoleName = _lookupNormalizer.NormalizeName(TenantAdminRole);
        var role = await _roleRepository.FindByNormalizedNameAsync(normalizedRoleName, ct);

        List<IdentityPermissionGrantEntity> hostRoleGrants = [];
        if (role is not null)
        {
            hostRoleGrants = await _permissionGrantRepository
                .GetGrantsByProvidersAsync("R", [role.Id.ToString()], ct);
        }

        // 2. Change ambient context to the new tenant so EF uses its connection settings
        IdentityUserEntity? identityUser = null;
        using (_currentTenant.Change(tenantId))
        {
            await using (var uow = _uowManager.Begin(new UnitOfWorkOptions { IsTransactional = true }, requiresNew: true))
            {
                identityUser = await _userManager.CreateAsync(
                    input.AdminUserName,
                    input.AdminEmail,
                    input.AdminPassword,
                    tenantId: tenantId);

                // 3. Assign TenantAdmin role to the new user
                Guid? assignedRoleId = null;
                if (role != null)
                {
                    var tenantRole = await _roleRepository.FindAsync(role.Id, ct);
                    if (tenantRole == null)
                    {
                        tenantRole = await _roleManager.CreateAsync(role.Name, tenantId, isStatic: true, isPublic: true);
                        await _roleRepository.InsertAsync(tenantRole, ct);
                    }
                    assignedRoleId = tenantRole.Id;
                }
                else
                {
                    // Fallback: Create a local TenantAdmin role if Host role is missing
                    var tenantRole = await _roleManager.CreateAsync(TenantAdminRole, tenantId, isStatic: true, isPublic: true);
                    await _roleRepository.InsertAsync(tenantRole, ct);
                    assignedRoleId = tenantRole.Id;
                }

                if (assignedRoleId.HasValue)
                {
                    identityUser.AddRole(assignedRoleId.Value, _timeProvider.GetUtcNow());
                }

                await _userRepository.InsertAsync(identityUser, ct);

                // 4. Seed permission grants for the newly created tenant role.
                if (assignedRoleId.HasValue && hostRoleGrants.Count > 0)
                {
                    var newRoleKey = assignedRoleId.Value.ToString();
                    foreach (var grant in hostRoleGrants)
                    {
                        var exists = await _permissionGrantRepository.FindAsync(grant.Name, "R", newRoleKey, ct);
                        if (exists is null)
                            await _permissionGrantRepository.InsertAsync(
                                new IdentityPermissionGrantEntity(
                                    Guid.CreateVersion7(), grant.Name, "R", newRoleKey,
                                    tenantId: tenantId, isGranted: grant.IsGranted), ct);
                    }
                }

                await uow.CompleteAsync();
            }

            // 5. Add user to the tenant host.
            if (identityUser is null)
            {
                throw new InvalidOperationException("IdentityUserEntity is null after creation");
            }

            using (_currentTenant.Change(null, null))
            {
                // Add user to the tenant
                var userTenantIndex = await _userTenantIndexRepository.InsertAsync(
                    new IdentityUserTenantIndexEntity(normalizedEmail: identityUser.NormalizedEmail,
                        normalizedUserName: identityUser.NormalizedUserName,
                        userId: identityUser.Id, tenantId: tenantId,
                        creationTime: _timeProvider.GetUtcNow()), ct);

                if (userTenantIndex is null)
                {
                    throw new InvalidOperationException("UserTenantIndex is null after creation");
                }
            }

            // 6. Automated login for the new admin
            return await LoginAsync(new LoginInput
            {
                UserNameOrEmail = input.AdminUserName,
                Password = input.AdminPassword
            }, ct);
        }
    }

    /// <inheritdoc />
    public async Task<IdentityUserDto> RegisterAsync(CreateIdentityUserInput input, CancellationToken ct)
    {
        await using var uow = _uowManager.Begin(
            new UnitOfWorkOptions { IsTransactional = true });

        var user = await _userManager.CreateAsync(
            input.UserName, input.Email, input.Password, cancellationToken: ct);

        if (input.PhoneNumber is not null) user.SetPhoneNumber(input.PhoneNumber);
        if (input.Name is not null) user.SetName(input.Name);
        if (input.Surname is not null) user.SetSurname(input.Surname);

        await _userRepository.InsertAsync(user);

        await RecordSecurityLogAsync("Register", IdentitySecurityLogActionConsts.LoginSucceeded,
            user.Id, user.UserName, ct);
        await _eventBus.PublishAsync(new UserCreatedEto(
            user.Id, user.UserName, user.Email, user.CreationTime)
        {
            TenantId = user.TenantId,
            OccurredTimeUtc = _timeProvider.GetUtcNow(),
            Version = 1
        }, ct);

        await uow.CompleteAsync();

        return MapToDto(user);
    }

    /// <inheritdoc />
    public async Task<AuthResultDto> RefreshTokenAsync(RefreshTokenInput input, CancellationToken ct)
    {
        await using var uow = _uowManager.Begin(
            new UnitOfWorkOptions { IsTransactional = true });

        var user = await _userRepository.FindByTokenAsync(
            JwtTokenService.RefreshTokenProvider,
            JwtTokenService.RefreshTokenName,
            input.RefreshToken, ct);

        if (user is null)
            throw new UnauthorizedAccessException(L["Identity_Auth_InvalidOrExpiredRefreshToken_Error_Message_Entry"]);

        // Check status
        if (user.Status != CMasterStatus.Active)
            throw new UnauthorizedAccessException("User account is not active.");

        var (roleIds, roleNames) = await GetRolesAsync(user, user.TenantId, ct);
        var currentRefreshToken = user.FindToken(JwtTokenService.RefreshTokenProvider, JwtTokenService.RefreshTokenName);
        var refreshIssuedAt = currentRefreshToken?.IssuedAtUnixSeconds ?? 0;
        var isRefreshSecurityVersionValid = await _securityVersionManager.IsIssuedAtValidAsync(
            refreshIssuedAt,
            user.Id.ToString(),
            roleNames,
            ct);

        if (!isRefreshSecurityVersionValid)
        {
            throw new SecurityVersionExpiredException();
        }

        // Rotate tokens
        var permissions = await ResolvePermissionsAsync(user.Id, roleIds, user.TenantId, ct);
        var accessToken = _jwtTokenService.GenerateAccessToken(
            user.Id, user.UserName, user.Email, user.TenantId, roleNames, permissions);
        var refreshToken = JwtTokenService.GenerateRefreshToken();
        var refreshExpiry = _jwtTokenService.GetRefreshTokenExpiration();

        user.SetToken(JwtTokenService.RefreshTokenProvider, JwtTokenService.RefreshTokenName,
            refreshToken, refreshExpiry, _timeProvider.GetUtcNow());

        await _userRepository.UpdateAsync(user);
        await uow.CompleteAsync();

        return new AuthResultDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtTokenService.AccessTokenExpiresInSeconds,
        };
    }

    /// <inheritdoc />
    public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await _userRepository.GetAsync(userId, ct);
        var (roleIds, roleNames) = await GetRolesAsync(user, user.TenantId, ct);

        var permissions = await ResolvePermissionsAsync(user.Id, roleIds, user.TenantId, ct);

        return new CurrentUserDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            UserName = user.UserName,
            Email = user.Email,
            Name = user.Name,
            Surname = user.Surname,
            Roles = [.. roleNames],
            Permissions = permissions
        };
    }

    // ─── Helpers ─────────────────────────────────────────────────────

    private async Task<List<UserTenantDto>> GetUserTenantsAsync(IdentityUserEntity user, CancellationToken ct)
    {
        var tenantIds = user.Roles
            .Where(r => r.TenantId != null)
            .Select(r => r.TenantId!.Value)
            .Distinct()
            .ToList();

        if (tenantIds.Count == 0) return [];

        var tenants = await _userTenantLookupService.GetTenantsAsync(tenantIds, ct);
        return tenants.ConvertAll(t => new UserTenantDto
        {
            Id = t.Id,
            Name = t.Name
        });
    }

    private async Task<IdentityUserEntity?> FindUserByLoginAsync(string userNameOrEmail, CancellationToken ct)
    {
        var normalized = _lookupNormalizer.NormalizeName(userNameOrEmail);

        // Try email first if it contains @
        if (userNameOrEmail.Contains('@'))
        {
            var byEmail = await _userRepository.FindByNormalizedEmailAsync(normalized, ct);
            if (byEmail is not null) return byEmail;
        }

        return await _userRepository.FindByNormalizedUserNameAsync(normalized, ct);
    }

    private async Task<(List<Guid> Ids, List<string> Names)> GetRolesAsync(
        IdentityUserEntity user, Guid? tenantId, CancellationToken ct)
    {
        using (_currentTenant.Change(tenantId))
        {
            // Get all role IDs from the user's Roles navigation property.
            var roleIds = user.Roles
                .Select(r => r.RoleId)
                .ToList();

            if (roleIds.Count == 0) return ([], []);

            var roles = await _roleRepository.GetListByIdsAsync(roleIds, ct);
            return (roleIds, roles.ConvertAll(r => r.Name));
        }
    }

    /// <summary>
    /// Resolves all permissions for a user by querying role-based ("R") and
    /// direct user-based ("U") permission grants.
    /// <para>Priority: user deny > user allow > role deny > role allow.</para>
    /// </summary>
    private async Task<List<string>> ResolvePermissionsAsync(
        Guid userId, List<Guid> roleIds, Guid? tenantId, CancellationToken ct)
    {
        using (_currentTenant.Change(tenantId))
        {
            // 0. Fetch role names to check for special roles
            var roles = await _roleRepository.GetListByIdsAsync(roleIds, ct);
            var roleNames = roles.ConvertAll(r => r.Name);

            // System Super Admin (Host only) gets absolute everything
            if (roleNames.Contains(SystemSuperAdminRole) && tenantId == null)
            {
                return await _permissionStore.GetAllPermissionsAsync(ct);
            }

            // 1. Role-based grants (ProviderName="R", ProviderKey=roleId)
            var roleResult = new Dictionary<string, bool>(StringComparer.Ordinal);
            if (roleIds.Count > 0)
            {
                var roleKeys = roleIds.ConvertAll(id => id.ToString());
                var roleGrants = await _permissionGrantRepository
                    .GetGrantsByProvidersAsync("R", roleKeys, ct);

                foreach (var g in roleGrants)
                {
                    // Among roles: deny wins (if any role denies, the permission is denied)
                    if (roleResult.TryGetValue(g.Name, out var existing))
                    {
                        if (!g.IsGranted) roleResult[g.Name] = false;
                    }
                    else
                    {
                        roleResult[g.Name] = g.IsGranted;
                    }
                }
            }

            // 2. User-specific grants (ProviderName="U", ProviderKey=userId)
            var userGrants = await _permissionGrantRepository
                .GetGrantsByProvidersAsync("U", [userId.ToString()], ct);

            // 3. Merge: user overrides role
            var final = new Dictionary<string, bool>(roleResult, StringComparer.Ordinal);
            foreach (var g in userGrants)
                final[g.Name] = g.IsGranted;

            var resolved = final.Where(kv => kv.Value).Select(kv => kv.Key).ToList();

            // 4. Global restriction for tenants: Intersect with Host's TenantAdmin permissions
            if (tenantId.HasValue)
            {
                using (_currentTenant.Change(null))
                {
                    var normalizedRoleName = _lookupNormalizer.NormalizeName(TenantAdminRole);
                    var hostAdminRole = await _roleRepository.FindByNormalizedNameAsync(normalizedRoleName, ct);
                    if (hostAdminRole != null)
                    {
                        var hostGrants = await _permissionGrantRepository
                            .GetGrantsByProvidersAsync("R", [hostAdminRole.Id.ToString()], ct);

                        var hostAllowed = hostGrants.Where(g => g.IsGranted).Select(g => g.Name).ToHashSet();
                        resolved = resolved.Where(hostAllowed.Contains).ToList();
                    }
                }
            }

            return resolved;
        }
    }

    private async Task RecordSecurityLogAsync(
        string identity, string action, Guid? userId, string? userName, CancellationToken ct)
    {
        var log = new IdentitySecurityLogEntity(
            id: Guid.CreateVersion7(),
            action: action,
            identity: identity,
            userId: userId,
            userName: userName,
            applicationName: "LHA.Identity",
            correlationId: _clientInfoProvider.CorrelationId,
            clientIpAddress: _clientInfoProvider.ClientIpAddress,
            browserInfo: _clientInfoProvider.BrowserInfo);

        await _securityLogRepository.InsertAsync(log, ct);
    }

    private static IdentityUserDto MapToDto(IdentityUserEntity user) => new()
    {
        Id = user.Id,
        TenantId = user.TenantId,
        UserName = user.UserName,
        Email = user.Email,
        EmailConfirmed = user.EmailConfirmed,
        PhoneNumber = user.PhoneNumber,
        PhoneNumberConfirmed = user.PhoneNumberConfirmed,
        TwoFactorEnabled = user.TwoFactorEnabled,
        LockoutEnabled = user.LockoutEnabled,
        LockoutEnd = user.LockoutEnd,
        AccessFailedCount = user.AccessFailedCount,
        Status = user.Status,
        Name = user.Name,
        Surname = user.Surname,
        ConcurrencyStamp = user.ConcurrencyStamp,
        CreationTime = user.CreationTime,
        CreatorId = user.CreatorId,
        LastModificationTime = user.LastModificationTime,
        LastModifierId = user.LastModifierId,
        IsDeleted = user.IsDeleted,
        DeletionTime = user.DeletionTime,
        DeleterId = user.DeleterId,
    };
}
