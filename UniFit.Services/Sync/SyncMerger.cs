using UniFit.Data.Backup;
using UniFit.Data.Repository;
using UniFit.Models;
using UniFit.Models.Equipment;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Models.Reminders;

namespace UniFit.Services.Sync;

/// <summary>
/// Makes one state out of two. Both devices calculate it on their own, so it must not matter which one is "here":
/// every rule needs a clear winner, also for a tie.
/// </summary>
public static class SyncMerger
{
    /// <summary>Everything of both. Where both changed the same thing, the newer change wins.</summary>
    public static RepositorySnapshot Merge(RepositorySnapshot here, RepositorySnapshot there)
    {
        var (own, other) = (VersionsOf(here), VersionsOf(there));
        var merged = own.Keys.Union(other.Keys).ToDictionary(id => id, id =>
            !own.TryGetValue(id, out var left) ? other[id]
            : !other.TryGetValue(id, out var right) ? left
            : Pick(left, right));

        // Two devices can have entered the same thing on their own, with different ids.
        KeepOne<WeightEntry, int>(merged, weight => weight.Day);
        KeepOne<EquipmentItem, (EquipmentType, double)>(merged, item => (item.Type, item.Kilograms));

        // Only one plan can run. The one with more workouts wins, so a new phone does not end a plan of many weeks.
        KeepOne<ActivePlan, int>(merged, _ => 0, plan => plan.CompletedWorkouts);
        return ToSnapshot(merged.Values, here);
    }

    /// <summary>Exactly what is there, together with the reminders of this device.</summary>
    public static RepositorySnapshot Replace(RepositorySnapshot here, RepositorySnapshot there) => ToSnapshot(VersionsOf(there).Values, here);

    /// <summary>What another device may know: everything but the reminders.</summary>
    public static RepositorySnapshot Shared(RepositorySnapshot snapshot) => ToSnapshot(VersionsOf(snapshot).Values, new RepositorySnapshot([], []));

    private sealed record Version(Guid Id, string Kind, IEntity? Entity, long ChangedAt);

    private static bool IsShared(string kind) => kind != nameof(Reminder);

    private static Dictionary<Guid, Version> VersionsOf(RepositorySnapshot snapshot)
    {
        var changes = snapshot.Changes.Where(change => IsShared(change.Kind)).ToDictionary(change => change.Id);
        var result = snapshot.Entities.Where(entity => IsShared(entity.GetType().Name))
            .ToDictionary(entity => entity.Id, entity => new Version(entity.Id, entity.GetType().Name, entity, changes.GetValueOrDefault(entity.Id)?.ChangedAt ?? 0));
        foreach (var change in changes.Values.Where(change => change.IsDeleted))
        {
            result.TryAdd(change.Id, new Version(change.Id, change.Kind, null, change.ChangedAt));
        }

        return result;
    }

    private static Version Pick(Version left, Version right)
    {
        var (winner, loser) = Compare(left, right) >= 0 ? (left, right) : (right, left);
        return winner.Entity is UserProfile profile && loser.Entity is UserProfile older ? winner with { Entity = Complete(profile, older) } : winner;
    }

    private static int Compare(Version left, Version right)
    {
        var result = left.ChangedAt.CompareTo(right.ChangedAt);
        if (result == 0)
        {
            // In doubt nothing gets deleted.
            result = (left.Entity is not null).CompareTo(right.Entity is not null);
        }

        return result == 0 && left.Entity is not null ? string.CompareOrdinal(TextOf(left.Entity), TextOf(right.Entity!)) : result;
    }

    private static string TextOf(IEntity entity) => Convert.ToBase64String(BackupContent.From([entity]).ToJson());

    // A new device has a profile with one answer from the welcome. It must not wipe out the filled one.
    private static UserProfile Complete(UserProfile profile, UserProfile older) => new()
    {
        Id = profile.Id,
        BirthYear = profile.BirthYear ?? older.BirthYear,
        Sex = profile.Sex ?? older.Sex,
        HeightCm = profile.HeightCm ?? older.HeightCm,
        RestingHeartRate = profile.RestingHeartRate ?? older.RestingHeartRate,
        MaximumHeartRate = profile.MaximumHeartRate ?? older.MaximumHeartRate,
        Activity = profile.Activity ?? older.Activity,
        OtherEnduranceMinutes = profile.OtherEnduranceMinutes ?? older.OtherEnduranceMinutes,
        WeeklyTarget = profile.WeeklyTarget,
    };

    private static void KeepOne<TEntity, TKey>(Dictionary<Guid, Version> versions, Func<TEntity, TKey> key, Func<TEntity, int>? rank = null)
        where TEntity : class, IEntity
    {
        var groups = versions.Values.Where(version => version.Entity is TEntity).GroupBy(version => key((TEntity)version.Entity!)).Where(group => group.Count() > 1).ToList();
        foreach (var group in groups)
        {
            var losers = group
                .OrderByDescending(version => rank?.Invoke((TEntity)version.Entity!) ?? 0)
                .ThenByDescending(version => version.ChangedAt)
                .ThenBy(version => version.Id)
                .Skip(1);
            foreach (var loser in losers)
            {
                // One more than its last change, so that it also goes away on a third device.
                versions[loser.Id] = loser with { Entity = null, ChangedAt = loser.ChangedAt + 1 };
            }
        }
    }

    private static RepositorySnapshot ToSnapshot(IEnumerable<Version> versions, RepositorySnapshot here)
    {
        var all = versions.ToList();
        return new RepositorySnapshot(
            [.. all.Where(version => version.Entity is not null).Select(version => version.Entity!), .. here.Entities.Where(entity => !IsShared(entity.GetType().Name))],
            [
                .. all.Where(version => version.ChangedAt > 0 || version.Entity is null)
                    .Select(version => new EntityChange { Id = version.Id, Kind = version.Kind, ChangedAt = version.ChangedAt, IsDeleted = version.Entity is null }),
                .. here.Changes.Where(change => !IsShared(change.Kind)),
            ]);
    }
}
