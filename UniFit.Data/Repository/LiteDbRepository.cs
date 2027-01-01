using LiteDB;
using UniFit.Models;
using UniFit.Models.Equipment;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Models.Reminders;
using UniFit.Models.Training;

namespace UniFit.Data.Repository;

/// <summary>LiteDB store used on every platform. The file is opened on first use.</summary>
public sealed class LiteDbRepository(string databasePath, TimeProvider? time = null) : IRepository, IDisposable
{
    static LiteDbRepository()
    {
        // The 6.0 preview builds demand this acknowledgement before they open a database.
        LiteDBPragmas.I_AM_AWARE_MY_DATABASE_BREAKS_WHEN_I_USE_THIS();
    }

    private readonly Lazy<LiteDatabase> database = new(() => new LiteDatabase(databasePath));
    private readonly TimeProvider time = time ?? TimeProvider.System;
    private readonly Lock gate = new();

    public Task<IReadOnlyList<TEntity>> GetAllAsync<TEntity>() where TEntity : class, IEntity =>
        Run<IReadOnlyList<TEntity>>(() => Collection<TEntity>().FindAll().ToList());

    public Task<TEntity?> FindAsync<TEntity>(Guid id) where TEntity : class, IEntity =>
        Run<TEntity?>(() => Collection<TEntity>().FindById(new BsonValue(id)));

    public Task SaveAsync<TEntity>(TEntity entity) where TEntity : class, IEntity => Run(() => InTransaction(() =>
    {
        Collection<TEntity>().Upsert(entity);
        Stamp<TEntity>(entity.Id, isDeleted: false);
    }));

    public Task DeleteAsync<TEntity>(Guid id) where TEntity : class, IEntity => Run(() => InTransaction(() =>
    {
        if (Collection<TEntity>().Delete(new BsonValue(id)))
        {
            Stamp<TEntity>(id, isDeleted: true);
        }
    }));

    public Task<RepositorySnapshot> ReadAllAsync() => Run(Read);

    public Task ChangeAllAsync(Func<RepositorySnapshot, RepositorySnapshot> change) => Run(() =>
    {
        var next = change(Read());
        return Write(next);
    });

    // Without any changes: the restored state counts as old. A later sync then brings back what is newer on other
    // devices, instead of deleting it there.
    public Task ReplaceAllAsync(IReadOnlyList<IEntity> entities) => Run(() => Write(new RepositorySnapshot(entities, [])));

    public void Dispose()
    {
        if (database.IsValueCreated)
        {
            database.Value.Dispose();
        }
    }

    private ILiteCollection<TEntity> Collection<TEntity>() => database.Value.GetCollection<TEntity>(typeof(TEntity).Name);

    private RepositorySnapshot Read() => new(
        [
            .. Collection<WorkoutRecord>().FindAll(),
            .. Collection<Goal>().FindAll(),
            .. Collection<UserPlan>().FindAll(),
            .. Collection<ActivePlan>().FindAll(),
            .. Collection<UserProfile>().FindAll(),
            .. Collection<WeightEntry>().FindAll(),
            .. Collection<EquipmentItem>().FindAll(),
            .. Collection<Reminder>().FindAll(),
        ],
        Collection<EntityChange>().FindAll().ToList());

    private bool Write(RepositorySnapshot next)
    {
        var target = database.Value;
        var names = target.GetCollectionNames().ToList();
        return InTransaction(() =>
        {
            foreach (var name in names)
            {
                target.GetCollection(name).DeleteAll();
            }

            foreach (var entity in next.Entities)
            {
                target.GetCollection(entity.GetType().Name).Upsert(target.Mapper.ToDocument(entity.GetType(), entity));
            }

            foreach (var entry in next.Changes)
            {
                Collection<EntityChange>().Upsert(entry);
            }
        });
    }

    private void Stamp<TEntity>(Guid id, bool isDeleted)
    {
        var changes = Collection<EntityChange>();
        var previous = changes.FindById(new BsonValue(id))?.ChangedAt ?? 0;
        changes.Upsert(new EntityChange
        {
            Id = id,
            Kind = typeof(TEntity).Name,
            ChangedAt = Math.Max(time.GetUtcNow().ToUnixTimeMilliseconds(), previous + 1),
            IsDeleted = isDeleted,
        });
    }

    private bool InTransaction(Action action)
    {
        var target = database.Value;
        target.BeginTrans();
        try
        {
            action();
            return target.Commit();
        }
        catch
        {
            target.Rollback();
            throw;
        }
    }

    // LiteDB is synchronous. The work leaves the UI thread and one lock keeps the calls in order.
    private Task<T> Run<T>(Func<T> action) => Task.Run(() =>
    {
        lock (gate)
        {
            return action();
        }
    });
}
