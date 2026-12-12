using LHA.Ddd.Domain;
using Microsoft.EntityFrameworkCore;

namespace LHA.EntityFrameworkCore;

/// <summary>
/// Extends <see cref="IRepository{TEntity,TKey}"/> with EF Core–specific members
/// for advanced scenarios requiring direct <see cref="DbContext"/> or <see cref="DbSet{TEntity}"/> access.
/// </summary>
/// <typeparam name="TEntity">The entity type.</typeparam>
/// <typeparam name="TKey">The entity key type.</typeparam>
public interface IEfCoreRepository<TEntity, in TKey> : IRepository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>
    where TKey : notnull
{
    /// <summary>
    /// Gets the underlying <see cref="DbContext"/> for this repository.
    /// </summary>
    Task<DbContext> GetDbContextAsync();

    /// <summary>
    /// Gets the <see cref="DbSet{TEntity}"/> for direct query access.
    /// </summary>
    Task<DbSet<TEntity>> GetDbSetAsync();

    /// <summary>
    /// Physically deletes an entity, bypassing soft-delete behavior where supported.
    /// </summary>
    Task HardDeleteAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Physically deletes an entity by its identifier, bypassing soft-delete behavior where supported.
    /// </summary>
    Task HardDeleteAsync(TKey id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Physically deletes multiple entities, bypassing soft-delete behavior where supported.
    /// </summary>
    Task HardDeleteManyAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);
}
