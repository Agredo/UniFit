using LiteDB;
using UniFit.Models;

namespace UniFit.Data.Repository;

/// <summary>LiteDB store used on every platform. The file is opened on first use.</summary>
public sealed class LiteDbRepository(string databasePath) : IRepository, IDisposable
{
    private readonly Lazy<LiteDatabase> database = new(() => new LiteDatabase(databasePath));
    private readonly Lock gate = new();

    public Task<IReadOnlyList<TEntity>> GetAllAsync<TEntity>() where TEntity : class, IEntity =>
        Run<IReadOnlyList<TEntity>>(() => Collection<TEntity>().FindAll().ToList());

    public Task<TEntity?> FindAsync<TEntity>(Guid id) where TEntity : class, IEntity =>
        Run<TEntity?>(() => Collection<TEntity>().FindById(new BsonValue(id)));

    public Task SaveAsync<TEntity>(TEntity entity) where TEntity : class, IEntity =>
        Run(() => Collection<TEntity>().Upsert(entity));

    public Task DeleteAsync<TEntity>(Guid id) where TEntity : class, IEntity =>
        Run(() => Collection<TEntity>().Delete(new BsonValue(id)));

    public void Dispose()
    {
        if (database.IsValueCreated)
        {
            database.Value.Dispose();
        }
    }

    private ILiteCollection<TEntity> Collection<TEntity>() => database.Value.GetCollection<TEntity>(typeof(TEntity).Name);

    // LiteDB is synchronous. The work leaves the UI thread and one lock keeps the calls in order.
    private Task<T> Run<T>(Func<T> action) => Task.Run(() =>
    {
        lock (gate)
        {
            return action();
        }
    });
}
