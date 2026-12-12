using LHA.Ddd.Domain;

namespace LHA.Identity.Domain;

/// <summary>
/// Repository abstraction for <see cref="IdentityClaimTypeEntity"/> persistence.
/// </summary>
public interface IIdentityClaimTypeRepository : IRepository<IdentityClaimTypeEntity, Guid>
{
    /// <summary>Checks if a claim type name already exists.</summary>
    Task<bool> AnyAsync(string name, Guid? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>Returns a paged list of claim types.</summary>
    Task<List<IdentityClaimTypeEntity>> GetListAsync(
        PagingParam paging,
        SorterParam? sorter = null,
        string? filter = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the total count matching the filter.</summary>
    Task<long> GetCountAsync(
        string? filter = null,
        CancellationToken cancellationToken = default);
}
