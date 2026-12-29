using UniFit.Data.Repository;
using UniFit.Models;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Feedback;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Time;

namespace UniFit.Tests;

internal sealed class FakeSettings : IAppSettings
{
    public string Language { get; set; } = "en";
    public bool OnlineAccess { get; set; }
    public bool Haptics { get; set; }
    public bool VoiceCues { get; set; }
    public bool ReadExercises { get; set; }
    public FigureStyle Figure { get; set; }
    public long ChangedAt { get; set; }
}

internal sealed class FakeTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class FakeTicker : ITicker
{
    public event EventHandler? Tick;
    public void Start() { }
    public void Stop() { }
    public void Raise() => Tick?.Invoke(this, EventArgs.Empty);
}

internal sealed class SilentCues : ICueService
{
    public void StepStarted(WorkoutStep step) { }
    public void CountdownTick() { }
    public void SetFinished() { }
    public void WorkoutFinished() { }
}

internal sealed class MemoryRepository : IRepository
{
    private readonly Dictionary<Guid, IEntity> items = [];

    public Task<RepositorySnapshot> ReadAllAsync() => Task.FromResult(new RepositorySnapshot([.. items.Values], []));

    public async Task ChangeAllAsync(Func<RepositorySnapshot, RepositorySnapshot> change) => await ReplaceAllAsync(change(await ReadAllAsync()).Entities);

    public Task<IReadOnlyList<TEntity>> GetAllAsync<TEntity>() where TEntity : class, IEntity =>
        Task.FromResult<IReadOnlyList<TEntity>>(items.Values.OfType<TEntity>().ToList());

    public Task<TEntity?> FindAsync<TEntity>(Guid id) where TEntity : class, IEntity =>
        Task.FromResult(items.GetValueOrDefault(id) as TEntity);

    public Task SaveAsync<TEntity>(TEntity entity) where TEntity : class, IEntity
    {
        items[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task ReplaceAllAsync(IReadOnlyList<IEntity> entities)
    {
        items.Clear();
        foreach (var entity in entities)
        {
            items[entity.Id] = entity;
        }

        return Task.CompletedTask;
    }

    public Task DeleteAsync<TEntity>(Guid id) where TEntity : class, IEntity
    {
        items.Remove(id);
        return Task.CompletedTask;
    }
}

internal sealed class NoReminders : IReminderService
{
    public Task<IReadOnlyList<Reminder>> GetAllAsync() => throw new NotSupportedException();
    public Task<Reminder?> AddAsync() => throw new NotSupportedException();
    public Task<bool> SaveAsync(Reminder reminder) => throw new NotSupportedException();
    public Task DeleteAsync(Guid id) => throw new NotSupportedException();
    public Task RefreshAsync() => Task.CompletedTask;
}
