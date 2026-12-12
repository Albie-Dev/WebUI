using LHA.Core;
using LHA.Ddd.Domain;

namespace LHA.Identity.Domain;

/// <summary>
/// Repository abstraction for <see cref="IdentityRoleEntity"/> persistence.
/// </summary>
public interface IIdentityRoleRepository : IRepository<IdentityRoleEntity, Guid>
{
    /// <summary>Finds a role by normalized name (tenant-scoped).</summary>
    Task<IdentityRoleEntity?> FindByNormalizedNameAsync(
        string normalizedName, CancellationToken cancellationToken = default);

    /// <summary>Returns a filtered and paged list of roles.</summary>
    Task<List<IdentityRoleEntity>> GetListAsync(
        PagingParam paging,
        SorterParam? sorter = null,
        string? filter = null,
        CMasterStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the total count matching the filter.</summary>
    Task<long> GetCountAsync(
        string? filter = null,
        CMasterStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns all default roles for the current tenant.</summary>
    Task<List<IdentityRoleEntity>> GetDefaultRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets roles by their IDs.</summary>
    Task<List<IdentityRoleEntity>> GetListByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
}
