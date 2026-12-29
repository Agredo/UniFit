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

    /// <summary>Everything at once, with the time of the changes.</summary>
    Task<RepositorySnapshot> ReadAllAsync();

    /// <summary>Turns the whole content into another one. Nothing can be saved in between, and if it fails, nothing changes.</summary>
    Task ChangeAllAsync(Func<RepositorySnapshot, RepositorySnapshot> change);
}
