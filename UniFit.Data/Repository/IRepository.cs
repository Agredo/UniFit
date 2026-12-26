using UniFit.Models;

namespace UniFit.Data.Repository;

public interface IRepository
{
    Task<IReadOnlyList<TEntity>> GetAllAsync<TEntity>() where TEntity : class, IEntity;
    Task<TEntity?> FindAsync<TEntity>(Guid id) where TEntity : class, IEntity;
    Task SaveAsync<TEntity>(TEntity entity) where TEntity : class, IEntity;
    Task DeleteAsync<TEntity>(Guid id) where TEntity : class, IEntity;
}
