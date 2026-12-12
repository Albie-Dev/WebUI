using LHA.Core;
using LHA.Ddd.Domain;
using LHA.Identity.Domain.Shared;
using LHA.MultiTenancy;

namespace LHA.Identity.Domain;

/// <summary>
/// The <c>IdentityUserEntity</c> aggregate root — core identity entity.
/// <para>
/// All mutations go through domain methods that enforce invariants
/// (unique email/username validated by <see cref="IdentityUserManager"/>)
/// and raise domain events.
/// </para>
/// </summary>
public sealed class IdentityUserEntity : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<IdentityUserRoleEntity> _roles = [];
    private readonly List<IdentityUserClaimEntity> _claims = [];
    private readonly List<IdentityUserLoginEntity> _logins = [];
    private readonly List<IdentityUserTokenEntity> _tokens = [];

    // ─── Tenant ──────────────────────────────────────────────────────

    /// <inheritdoc />
    public Guid? TenantId { get; private set; }

    // ─── Credentials & Identity ──────────────────────────────────────

    /// <summary>Unique login name.</summary>
    public string UserName { get; private set; } = null!;

    /// <summary>Upper-cased user name for case-insensitive lookups.</summary>
    public string NormalizedUserName { get; private set; } = null!;

    /// <summary>Email address.</summary>
    public string Email { get; private set; } = null!;

    /// <summary>Upper-cased email for case-insensitive lookups.</summary>
    public string NormalizedEmail { get; private set; } = null!;

    /// <summary>Whether the email has been confirmed.</summary>
    public bool EmailConfirmed { get; private set; }

    /// <summary>Hashed password (BCrypt or PBKDF2).</summary>
    public string PasswordHash { get; private set; } = null!;

    /// <summary>
    /// Random value that changes whenever credentials change
    /// (password, roles, logins, 2FA). Used for cache-busting and token invalidation.
    /// </summary>
    public string SecurityStamp { get; private set; } = null!;

    // ─── Phone ───────────────────────────────────────────────────────

    /// <summary>Phone number (optional).</summary>
    public string? PhoneNumber { get; private set; }

    /// <summary>Whether the phone number has been confirmed.</summary>
    public bool PhoneNumberConfirmed { get; private set; }

    // ─── Two-Factor ──────────────────────────────────────────────────

    /// <summary>Whether two-factor authentication is enabled.</summary>
    public bool TwoFactorEnabled { get; private set; }

    // ─── Lockout ─────────────────────────────────────────────────────

    /// <summary>UTC time when lockout ends. <c>null</c> means not locked out.</summary>
    public DateTimeOffset? LockoutEnd { get; private set; }

    /// <summary>Whether lockout is enabled for this user.</summary>
    public bool LockoutEnabled { get; private set; } = true;

    /// <summary>Number of consecutive failed login attempts.</summary>
    public int AccessFailedCount { get; private set; }

    // ─── Status ──────────────────────────────────────────────────────

    /// <summary>Active / Inactive status.</summary>
    public CMasterStatus Status { get; private set; }

    // ─── Profile ─────────────────────────────────────────────────────

    /// <summary>First name.</summary>
    public string? Name { get; private set; }

    /// <summary>Last name.</summary>
    public string? Surname { get; private set; }

    // ─── Navigation collections (private backing fields) ─────────────

    /// <summary>Roles assigned to this user.</summary>
    public IReadOnlyCollection<IdentityUserRoleEntity> Roles => _roles.AsReadOnly();

    /// <summary>Claims associated with this user.</summary>
    public IReadOnlyCollection<IdentityUserClaimEntity> Claims => _claims.AsReadOnly();

    /// <summary>External login providers linked to this user.</summary>
    public IReadOnlyCollection<IdentityUserLoginEntity> Logins => _logins.AsReadOnly();

    /// <summary>Tokens (refresh tokens, authenticator tokens, etc.).</summary>
    public IReadOnlyCollection<IdentityUserTokenEntity> Tokens => _tokens.AsReadOnly();

    // ─── Constructors ────────────────────────────────────────────────

    /// <summary>EF Core constructor.</summary>
    private IdentityUserEntity() { }

    /// <summary>
    /// Creates a new identity user. Called only by <see cref="IdentityUserManager"/>.
    /// </summary>
    internal IdentityUserEntity(
        Guid id,
        string userName,
        string email,
        Guid? tenantId,
        DateTimeOffset occurredAt)
    {
        Id = id;
        TenantId = tenantId;
        SecurityStamp = Guid.NewGuid().ToString("N");
        Status = CMasterStatus.Active;

        SetUserNameInternal(userName);
        SetEmailInternal(email);

        AddDomainEvent(new UserCreatedDomainEvent(Id, UserName, Email, TenantId), occurredAt);
    }

    // ─── UserName ────────────────────────────────────────────────────

    /// <summary>
    /// Changes the user name. Uniqueness must be validated by <see cref="IdentityUserManager"/>.
    /// </summary>
    public IdentityUserEntity SetUserName(string userName)
    {
        SetUserNameInternal(userName);
        return this;
    }

    /// <summary>Sets the normalized user name (used by lookup normalizer).</summary>
    internal IdentityUserEntity SetNormalizedUserName(string normalizedUserName)
    {
        NormalizedUserName = normalizedUserName;
        return this;
    }

    // ─── Email ───────────────────────────────────────────────────────

    /// <summary>
    /// Changes the email. Uniqueness must be validated by <see cref="IdentityUserManager"/>.
    /// </summary>
    public IdentityUserEntity SetEmail(string email)
    {
        SetEmailInternal(email);
        EmailConfirmed = false;
        return this;
    }

    /// <summary>Sets the normalized email (used by lookup normalizer).</summary>
    internal IdentityUserEntity SetNormalizedEmail(string normalizedEmail)
    {
        NormalizedEmail = normalizedEmail;
        return this;
    }

    /// <summary>Marks the email as confirmed.</summary>
    public IdentityUserEntity ConfirmEmail()
    {
        EmailConfirmed = true;
        return this;
    }

    // ─── Password ────────────────────────────────────────────────────

    /// <summary>Sets the password hash. Called by <see cref="IdentityUserManager"/>.</summary>
    internal IdentityUserEntity SetPasswordHash(string passwordHash, DateTimeOffset occurredAt)
    {
        PasswordHash = passwordHash;
        RotateSecurityStamp();
        AddDomainEvent(new UserPasswordChangedDomainEvent(Id), occurredAt);
        return this;
    }

    // ─── Phone ───────────────────────────────────────────────────────

    /// <summary>Sets the phone number.</summary>
    public IdentityUserEntity SetPhoneNumber(string? phoneNumber)
    {
        if (phoneNumber?.Length > IdentityUserConsts.MaxPhoneNumberLength)
            throw new ArgumentException(
                $"Phone number must not exceed {IdentityUserConsts.MaxPhoneNumberLength} characters.",
                nameof(phoneNumber));

        PhoneNumber = phoneNumber;
        PhoneNumberConfirmed = false;
        return this;
    }

    /// <summary>Marks the phone number as confirmed.</summary>
    public IdentityUserEntity ConfirmPhoneNumber()
    {
        PhoneNumberConfirmed = true;
        return this;
    }

    // ─── Profile ─────────────────────────────────────────────────────

    /// <summary>Sets the display name (first name).</summary>
    public IdentityUserEntity SetName(string? name)
    {
        if (name?.Length > IdentityUserConsts.MaxNameLength)
            throw new ArgumentException(
                $"Name must not exceed {IdentityUserConsts.MaxNameLength} characters.", nameof(name));
        Name = name;
        return this;
    }

    /// <summary>Sets the surname (last name).</summary>
    public IdentityUserEntity SetSurname(string? surname)
    {
        if (surname?.Length > IdentityUserConsts.MaxSurnameLength)
            throw new ArgumentException(
                $"Surname must not exceed {IdentityUserConsts.MaxSurnameLength} characters.", nameof(surname));
        Surname = surname;
        return this;
    }

    // ─── Two-Factor ──────────────────────────────────────────────────

    /// <summary>Enables or disables two-factor authentication.</summary>
    public IdentityUserEntity SetTwoFactorEnabled(bool enabled)
    {
        TwoFactorEnabled = enabled;
        RotateSecurityStamp();
        return this;
    }

    // ─── Lockout ─────────────────────────────────────────────────────

    /// <summary>Sets whether lockout is enabled for this user.</summary>
    public IdentityUserEntity SetLockoutEnabled(bool enabled)
    {
        LockoutEnabled = enabled;
        return this;
    }

    /// <summary>Records a failed login attempt. Returns the new failed count.</summary>
    public int IncrementAccessFailedCount()
    {
        AccessFailedCount++;
        return AccessFailedCount;
    }

    /// <summary>Resets the failed login count and clears any lockout.</summary>
    public IdentityUserEntity ResetAccessFailedCount()
    {
        AccessFailedCount = 0;
        LockoutEnd = null;
        return this;
    }

    /// <summary>Locks the user out until the specified time.</summary>
    public IdentityUserEntity LockUntil(DateTimeOffset lockoutEnd, DateTimeOffset occurredAt)
    {
        LockoutEnd = lockoutEnd;
        AddDomainEvent(new UserLockedOutDomainEvent(Id, lockoutEnd), occurredAt);
        return this;
    }

    /// <summary>Returns <c>true</c> if the user is currently locked out.</summary>
    public bool IsLockedOutAt(DateTimeOffset now)
        => LockoutEnabled && LockoutEnd.HasValue && LockoutEnd > now;

    // ─── Activation ──────────────────────────────────────────────────

    /// <summary>Activates the user.</summary>
    public IdentityUserEntity Activate()
    {
        if (Status == CMasterStatus.Active) return this;
        Status = CMasterStatus.Active;
        return this;
    }

    /// <summary>Deactivates the user.</summary>
    public IdentityUserEntity Deactivate()
    {
        if (Status == CMasterStatus.InActive) return this;
        Status = CMasterStatus.InActive;
        return this;
    }

    // ─── Roles ───────────────────────────────────────────────────────

    /// <summary>Adds a role if not already assigned.</summary>
    public IdentityUserEntity AddRole(Guid roleId, DateTimeOffset occurredAt)
    {
        if (_roles.Any(r => r.RoleId == roleId)) return this;

        _roles.Add(new IdentityUserRoleEntity(Id, roleId, TenantId));
        RotateSecurityStamp();
        AddDomainEvent(new UserRoleChangedDomainEvent(Id, roleId, IsAdded: true), occurredAt);
        return this;
    }

    /// <summary>Removes a role.</summary>
    public IdentityUserEntity RemoveRole(Guid roleId, DateTimeOffset occurredAt)
    {
        var existing = _roles.FirstOrDefault(r => r.RoleId == roleId);
        if (existing is null) return this;

        _roles.Remove(existing);
        RotateSecurityStamp();
        AddDomainEvent(new UserRoleChangedDomainEvent(Id, roleId, IsAdded: false), occurredAt);
        return this;
    }

    /// <summary>Checks if the user has a specific role.</summary>
    public bool HasRole(Guid roleId) => _roles.Any(r => r.RoleId == roleId);

    // ─── Claims ──────────────────────────────────────────────────────

    /// <summary>Adds a claim.</summary>
    public IdentityUserEntity AddClaim(string claimType, string claimValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(claimType);
        ArgumentException.ThrowIfNullOrWhiteSpace(claimValue);

        if (_claims.Any(c => c.ClaimType == claimType && c.ClaimValue == claimValue))
            return this;

        _claims.Add(new IdentityUserClaimEntity(Id, claimType, claimValue, TenantId));
        return this;
    }

    /// <summary>Removes all claims with the given type.</summary>
    public IdentityUserEntity RemoveClaims(string claimType)
    {
        _claims.RemoveAll(c => c.ClaimType == claimType);
        return this;
    }

    /// <summary>Replaces all claims of a given type with a new value.</summary>
    public IdentityUserEntity ReplaceClaim(string claimType, string oldValue, string newValue)
    {
        var existing = _claims.FirstOrDefault(c => c.ClaimType == claimType && c.ClaimValue == oldValue);
        if (existing is not null)
        {
            _claims.Remove(existing);
            _claims.Add(new IdentityUserClaimEntity(Id, claimType, newValue, TenantId));
        }
        return this;
    }

    // ─── Logins ──────────────────────────────────────────────────────

    /// <summary>Adds an external login provider link.</summary>
    public IdentityUserEntity AddLogin(string loginProvider, string providerKey, string? providerDisplayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerKey);

        if (_logins.Any(l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey))
            return this;

        _logins.Add(new IdentityUserLoginEntity(Id, loginProvider, providerKey, providerDisplayName, TenantId));
        RotateSecurityStamp();
        return this;
    }

    /// <summary>Removes an external login provider link.</summary>
    public IdentityUserEntity RemoveLogin(string loginProvider, string providerKey)
    {
        var existing = _logins.FirstOrDefault(
            l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey);
        if (existing is not null) _logins.Remove(existing);
        return this;
    }

    // ─── Tokens ──────────────────────────────────────────────────────

    /// <summary>Sets (adds or updates) a user token.</summary>
    public IdentityUserEntity SetToken(
        string loginProvider,
        string name,
        string value,
        DateTimeOffset? expiresAt,
        DateTimeOffset issuedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var existing = _tokens.FirstOrDefault(
            t => t.LoginProvider == loginProvider && t.Name == name);

        if (existing is not null)
        {
            existing.SetValue(value, expiresAt, issuedAt);
        }
        else
        {
            _tokens.Add(new IdentityUserTokenEntity(Id, loginProvider, name, value, expiresAt, TenantId, issuedAt));
        }

        return this;
    }

    /// <summary>Removes a user token.</summary>
    public IdentityUserEntity RemoveToken(string loginProvider, string name)
    {
        var existing = _tokens.FirstOrDefault(
            t => t.LoginProvider == loginProvider && t.Name == name);
        if (existing is not null) _tokens.Remove(existing);
        return this;
    }

    /// <summary>Finds a token value.</summary>
    public string? FindTokenValue(string loginProvider, string name)
        => _tokens.FirstOrDefault(
            t => t.LoginProvider == loginProvider && t.Name == name)?.Value;

    public IdentityUserTokenEntity? FindToken(string loginProvider, string name)
        => _tokens.FirstOrDefault(
            t => t.LoginProvider == loginProvider && t.Name == name);

    // ─── Security Stamp ──────────────────────────────────────────────

    /// <summary>Generates a new security stamp (invalidates existing tokens).</summary>
    public IdentityUserEntity RotateSecurityStamp()
    {
        SecurityStamp = Guid.NewGuid().ToString("N");
        return this;
    }

    // ─── Internal helpers ────────────────────────────────────────────

    private void SetUserNameInternal(string userName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        if (userName.Length > IdentityUserConsts.MaxUserNameLength)
            throw new ArgumentException(
                $"User name must not exceed {IdentityUserConsts.MaxUserNameLength} characters.",
                nameof(userName));

        UserName = userName.Trim();
        NormalizedUserName = UserName.ToUpperInvariant();
    }

    private void SetEmailInternal(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        if (email.Length > IdentityUserConsts.MaxEmailLength)
            throw new ArgumentException(
                $"Email must not exceed {IdentityUserConsts.MaxEmailLength} characters.",
                nameof(email));

        Email = email.Trim();
        NormalizedEmail = Email.ToUpperInvariant();
    }
}
