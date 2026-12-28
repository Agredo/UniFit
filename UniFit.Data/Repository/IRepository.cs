using UniFit.Models;

namespace UniFit.Data.Repository;

public interface IRepository
{
    Task<IReadOnlyList<TEntity>> GetAllAsync<TEntity>() where TEntity : class, IEntity;
    Task<TEntity?> FindAsync<TEntity>(Guid id) where TEntity : class, IEntity;
    Task SaveAsync<TEntity>(TEntity entity) where TEntity : class, IEntity;
    Task DeleteAsync<TEntity>(Guid id) where TEntity : class, IEntity;

    /// <summary>Deletes everything and stores the given entities instead. If that fails, nothing changes.</summary>
    Task ReplaceAllAsync(IReadOnlyList<IEntity> entities);
}
