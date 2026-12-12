using LHA.Auditing;
using LHA.EntityFrameworkCore;
using LHA.Identity.Domain;
using LHA.MultiTenancy;
using LHA.Core.Users;
using Microsoft.EntityFrameworkCore;

namespace LHA.Identity.EntityFrameworkCore;

/// <summary>
/// EF Core DbContext for the Identity module.
/// <para>
/// Implements <see cref="IHasEventOutbox"/> and <see cref="IHasEventInbox"/> for
/// transactional outbox/inbox domain event delivery.
/// </para>
/// </summary>
public sealed class IdentityDbContext
    : LhaDbContext<IdentityDbContext>, IHasEventOutbox, IHasEventInbox
{
    // ─── Aggregate roots ─────────────────────────────────────────────
    public DbSet<IdentityUserEntity> Users => Set<IdentityUserEntity>();
    public DbSet<IdentityRoleEntity> Roles => Set<IdentityRoleEntity>();
    public DbSet<IdentityClaimTypeEntity> ClaimTypes => Set<IdentityClaimTypeEntity>();

    // ─── Sub-entities ────────────────────────────────────────────────
    public DbSet<IdentityUserRoleEntity> UserRoles => Set<IdentityUserRoleEntity>();
    public DbSet<IdentityUserClaimEntity> UserClaims => Set<IdentityUserClaimEntity>();
    public DbSet<IdentityUserLoginEntity> UserLogins => Set<IdentityUserLoginEntity>();
    public DbSet<IdentityUserTokenEntity> UserTokens => Set<IdentityUserTokenEntity>();
    public DbSet<IdentityRoleClaimEntity> RoleClaims => Set<IdentityRoleClaimEntity>();

    // ─── Standalone entities ─────────────────────────────────────────
    public DbSet<IdentitySecurityLogEntity> SecurityLogs => Set<IdentitySecurityLogEntity>();
    public DbSet<IdentityPermissionGrantEntity> PermissionGrants => Set<IdentityPermissionGrantEntity>();
    public DbSet<IdentityUserTenantIndexEntity> UserTenantIndexes => Set<IdentityUserTenantIndexEntity>();

    // ─── Outbox / Inbox ──────────────────────────────────────────────
    /// <inheritdoc />
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
    /// <inheritdoc />
    public DbSet<InboxMessageEntity> InboxMessages => Set<InboxMessageEntity>();

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public IdentityDbContext(
        DbContextOptions<IdentityDbContext> options,
        IAuditPropertySetter? auditPropertySetter = null,
        ICurrentTenant? currentTenant = null,
        ICurrentUser? currentUser = null)
        : base(options, auditPropertySetter, currentTenant, currentUser)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureIdentity();
        modelBuilder.TryConfigureEventBus<IdentityDbContext>();
        
        // Apply global query filters (IMultiTenant, ISoftDelete) after entities are added
        ApplyGlobalFilters(modelBuilder);
    }
}
