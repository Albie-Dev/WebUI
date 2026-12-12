using LHA.Ddd.Domain;

namespace LHA.Identity.Domain;

/// <summary>
/// Repository abstraction for <see cref="IdentitySecurityLogEntity"/> persistence.
/// </summary>
public interface IIdentitySecurityLogRepository : IRepository<IdentitySecurityLogEntity, Guid>
{
    /// <summary>Returns a filtered and paged list of security logs.</summary>
    Task<List<IdentitySecurityLogEntity>> GetListAsync(
        PagingParam paging,
        SorterParam? sorter = null,
        string? filter = null,
        Guid? userId = null,
        string? action = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the total count matching the filter.</summary>
    Task<long> GetCountAsync(
        string? filter = null,
        Guid? userId = null,
        string? action = null,
        CancellationToken cancellationToken = default);
}
