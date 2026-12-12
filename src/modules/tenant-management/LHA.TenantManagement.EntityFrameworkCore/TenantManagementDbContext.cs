using LHA.Auditing;
using LHA.EntityFrameworkCore;
using LHA.MultiTenancy;
using LHA.Core.Users;
using LHA.TenantManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace LHA.TenantManagement.EntityFrameworkCore;

/// <summary>
/// EF Core DbContext for the Tenant Management module.
/// <para>
/// Implements <see cref="IHasEventOutbox"/> and <see cref="IHasEventInbox"/> to opt into
/// the transactional outbox/inbox pattern for domain event delivery.
/// </para>
/// </summary>
public sealed class TenantManagementDbContext
    : LhaDbContext<TenantManagementDbContext>, IHasEventOutbox, IHasEventInbox
{
    public DbSet<TenantEntity> Tenants => Set<TenantEntity>();
    public DbSet<TenantConnectionStringEntity> TenantConnectionStrings => Set<TenantConnectionStringEntity>();

    /// <inheritdoc />
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();

    /// <inheritdoc />
    public DbSet<InboxMessageEntity> InboxMessages => Set<InboxMessageEntity>();

    public TenantManagementDbContext(DbContextOptions<TenantManagementDbContext> options)
        : base(options)
    {
    }

    public TenantManagementDbContext(
        DbContextOptions<TenantManagementDbContext> options,
        IAuditPropertySetter? auditPropertySetter = null,
        ICurrentTenant? currentTenant = null,
        ICurrentUser? currentUser = null)
        : base(options, auditPropertySetter, currentTenant, currentUser)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureTenantManagement();
        modelBuilder.TryConfigureEventBus<TenantManagementDbContext>();
        
        // Apply global query filters (IMultiTenant, ISoftDelete) after entities are added
        ApplyGlobalFilters(modelBuilder);
    }
}
