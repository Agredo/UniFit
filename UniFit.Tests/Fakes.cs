using AgredoApplication.MVVM.Services.Abstractions.Storage;
using UniFit.Data.Repository;
using UniFit.Models;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Feedback;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Time;
using UniFit.Services.UniTracks;

namespace UniFit.Tests;

internal sealed class FakeSettings : IAppSettings
{
    public string Language { get; set; } = "en";
    public bool OnlineAccess { get; set; }
    public bool Haptics { get; set; }
    public bool VoiceCues { get; set; }
    public bool ReadExercises { get; set; }
    public bool ReadMistakes { get; set; } = true;
    public FigureStyle Figure { get; set; }
    public bool GoldenFigure { get; set; }
    public bool SharesWithUniTracks { get; set; }
    public long ChangedAt { get; set; }
}

internal sealed class FakePreferences : IPreferences
{
    private readonly Dictionary<string, object?> values = [];

    public string Get(string key, string defaultValue, string? sharedName = null) => Read(key, defaultValue);
    public bool Get(string key, bool defaultValue, string? sharedName = null) => Read(key, defaultValue);
    public int Get(string key, int defaultValue, string? sharedName = null) => Read(key, defaultValue);
    public double Get(string key, double defaultValue, string? sharedName = null) => Read(key, defaultValue);
    public float Get(string key, float defaultValue, string? sharedName = null) => Read(key, defaultValue);
    public long Get(string key, long defaultValue, string? sharedName = null) => Read(key, defaultValue);
    public void Set(string key, string? value, string? sharedName = null) => values[key] = value;
    public void Set(string key, bool value, string? sharedName = null) => values[key] = value;
    public void Set(string key, int value, string? sharedName = null) => values[key] = value;
    public void Set(string key, double value, string? sharedName = null) => values[key] = value;
    public void Set(string key, float value, string? sharedName = null) => values[key] = value;
    public void Set(string key, long value, string? sharedName = null) => values[key] = value;
    public bool ContainsKey(string key, string? sharedName = null) => values.ContainsKey(key);
    public void Remove(string key, string? sharedName = null) => values.Remove(key);
    public void Clear(string? sharedName = null) => values.Clear();

    private T Read<T>(string key, T defaultValue) => values.TryGetValue(key, out var value) ? (T)value! : defaultValue;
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
    public void StepStarted(WorkoutStep step, bool isAnnounced) { }
    public void RestStarted(WorkoutStep next) { }
    public void CountdownTick() { }
    public void SetFinished() { }
    public void WorkoutFinished() { }
    public void Stop() { }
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

internal sealed class NoUniTracks : IUniTracksLink
{
    public bool IsOn => false;
    public Task<bool> IsAvailableAsync() => Task.FromResult(false);
    public Task SwitchAsync(bool isOn) => throw new NotSupportedException();
    public Task RefreshAsync() => Task.CompletedTask;
}

internal sealed class NoReminders : IReminderService
{
    public Task<IReadOnlyList<Reminder>> GetAllAsync() => throw new NotSupportedException();
    public Task<Reminder?> AddAsync() => throw new NotSupportedException();
    public Task<bool> SaveAsync(Reminder reminder) => throw new NotSupportedException();
    public Task DeleteAsync(Guid id) => throw new NotSupportedException();
    public Task RefreshAsync() => Task.CompletedTask;
}
