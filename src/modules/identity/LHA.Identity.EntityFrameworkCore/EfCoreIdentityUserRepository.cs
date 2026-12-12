using LHA.Core;
using LHA.Ddd.Domain;
using LHA.EntityFrameworkCore;
using LHA.Identity.Domain;
using LHA.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace LHA.Identity.EntityFrameworkCore;

/// <summary>
/// EF Core implementation of <see cref="IIdentityUserRepository"/>.
/// Eagerly includes sub-entity collections for rich aggregate hydration.
/// </summary>
public sealed class EfCoreIdentityUserRepository
    : EfCoreRepository<IdentityDbContext, IdentityUserEntity, Guid>, IIdentityUserRepository
{
    private readonly ICurrentTenant _currentTenant;
    private readonly TimeProvider _timeProvider;
    private static readonly string[] SearchColumns = ["UserName", "Email", "Name", "Surname"];

    public EfCoreIdentityUserRepository(
        IDbContextProvider<IdentityDbContext> dbContextProvider,
        ICurrentTenant currentTenant,
        TimeProvider timeProvider)
        : base(dbContextProvider)
    {
        _currentTenant = currentTenant;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public override async Task<IdentityUserEntity?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await IncludeAll(dbSet)
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => 
                (_currentTenant.Id == null || u.TenantId == _currentTenant.Id) && 
                u.Id == id, 
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IdentityUserEntity?> FindByNormalizedUserNameAsync(
        string normalizedUserName, CancellationToken cancellationToken)
    {
        var dbSet = await GetDbSetAsync();
        return await IncludeAll(dbSet)
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => 
                (_currentTenant.Id == null || u.TenantId == _currentTenant.Id) && 
                u.NormalizedUserName == normalizedUserName, 
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IdentityUserEntity?> FindByNormalizedEmailAsync(
        string normalizedEmail, CancellationToken cancellationToken)
    {
        var dbSet = await GetDbSetAsync();
        return await IncludeAll(dbSet)
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => 
                (_currentTenant.Id == null || u.TenantId == _currentTenant.Id) && 
                u.NormalizedEmail == normalizedEmail, 
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IdentityUserEntity?> FindByLoginAsync(
        string loginProvider, string providerKey, CancellationToken cancellationToken)
    {
        var dbSet = await GetDbSetAsync();
        return await IncludeAll(dbSet)
            .Where(u => u.Logins.Any(l => l.LoginProvider == loginProvider && l.ProviderKey == providerKey))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IdentityUserEntity?> FindByTokenAsync(
        string loginProvider, string name, string value, CancellationToken cancellationToken)
    {
        var dbSet = await GetDbSetAsync();
        var now = _timeProvider.GetUtcNow();
        return await IncludeAll(dbSet)
            .Where(u => u.Tokens.Any(t =>
                t.LoginProvider == loginProvider &&
                t.Name == name &&
                t.Value == value &&
                (t.ExpirationTime == null || t.ExpirationTime > now)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<IdentityUserEntity>> GetListAsync(
        PagingParam paging,
        SorterParam? sorter = null,
        string? filter = null,
        CMasterStatus? status = null,
        Guid? roleId = null,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();

        return await IncludeAll(dbSet)
            .IgnoreQueryFilters()
            .Where(u => _currentTenant.Id == null || u.TenantId == _currentTenant.Id)
            .SearchDynamic(filter, SearchColumns)
            .WhereIf(status.HasValue, u => u.Status == status!.Value)
            .WhereIf(roleId.HasValue, u => u.Roles.Any(r => r.RoleId == roleId!.Value))
            .SortByDynamic(sorter, defaultProperty: "UserName")
            .PageBy(paging)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long> GetCountAsync(
        string? filter, CMasterStatus? status, Guid? roleId,
        CancellationToken cancellationToken)
    {
        var dbSet = await GetDbSetAsync();

        return await dbSet.AsQueryable()
            .IgnoreQueryFilters()
            .Where(u => _currentTenant.Id == null || u.TenantId == _currentTenant.Id)
            .SearchDynamic(filter, SearchColumns)
            .WhereIf(status.HasValue, u => u.Status == status!.Value)
            .WhereIf(roleId.HasValue, u => u.Roles.Any(r => r.RoleId == roleId!.Value))
            .LongCountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Guid>> GetRoleIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var dbContext = await GetDbContextAsync();
        return await dbContext.Set<IdentityUserRoleEntity>()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.RoleId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<IdentityUserEntity>> GetUsersInRoleAsync(
        Guid roleId, CancellationToken cancellationToken)
    {
        var dbSet = await GetDbSetAsync();
        return await IncludeAll(dbSet)
            .Where(u => u.Roles.Any(r => r.RoleId == roleId))
            .ToListAsync(cancellationToken);
    }

    // ─── Helpers ─────────────────────────────────────────────────────

    private static IQueryable<IdentityUserEntity> IncludeAll(IQueryable<IdentityUserEntity> query)
        => query
            .AsSplitQuery()
            .Include(u => u.Roles)
            .Include(u => u.Claims)
            .Include(u => u.Logins)
            .Include(u => u.Tokens);
}
