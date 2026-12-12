using LHA.Auditing;
using LHA.EntityFrameworkCore;
using LHA.MultiTenancy;
using LHA.Core.Users;
using LHA.PermissionManagement.Domain.PermissionDefinitions;
using LHA.PermissionManagement.Domain.PermissionGrants;
using LHA.PermissionManagement.Domain.PermissionGroups;
using LHA.PermissionManagement.Domain.PermissionTemplates;
using Microsoft.EntityFrameworkCore;

namespace LHA.PermissionManagement.EntityFrameworkCore;

public sealed class PermissionManagementDbContext
    : LhaDbContext<PermissionManagementDbContext>, IHasEventOutbox, IHasEventInbox
{
    public DbSet<PermissionDefinitionEntity> PermissionDefinitions => Set<PermissionDefinitionEntity>();
    public DbSet<PermissionGroupEntity> PermissionGroups => Set<PermissionGroupEntity>();
    public DbSet<PermissionGroupItemEntity> PermissionGroupItems => Set<PermissionGroupItemEntity>();
    public DbSet<PermissionTemplateEntity> PermissionTemplates => Set<PermissionTemplateEntity>();
    public DbSet<PermissionTemplateItemEntity> PermissionTemplateItems => Set<PermissionTemplateItemEntity>();
    public DbSet<PermissionGrantEntity> PermissionGrants => Set<PermissionGrantEntity>();

    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
    public DbSet<InboxMessageEntity> InboxMessages => Set<InboxMessageEntity>();

    public PermissionManagementDbContext(
        DbContextOptions<PermissionManagementDbContext> options)
        : base(options)
    {
    }

    public PermissionManagementDbContext(
        DbContextOptions<PermissionManagementDbContext> options,
        IAuditPropertySetter? auditPropertySetter = null,
        ICurrentTenant? currentTenant = null,
        ICurrentUser? currentUser = null)
        : base(options, auditPropertySetter, currentTenant, currentUser)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigurePermissionManagement();
        modelBuilder.TryConfigureEventBus<PermissionManagementDbContext>();
        
        // Apply global query filters (IMultiTenant, ISoftDelete) after entities are added
        ApplyGlobalFilters(modelBuilder);
    }
}
