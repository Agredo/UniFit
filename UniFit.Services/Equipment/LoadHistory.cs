using UniFit.Models.Goals;
using UniFit.Models.Training;

namespace UniFit.Services.Equipment;

/// <param name="Day">Day of the session.</param>
/// <param name="Kilograms">The weight the session ended with.</param>
/// <param name="Done">Repetitions or seconds of the sets with this weight.</param>
/// <param name="HasMissed">True when a set stayed below what was planned.</param>
/// <param name="Effort">How the session felt.</param>
public sealed record LastLoad(int Day, double Kilograms, IReadOnlyList<int> Done, bool HasMissed, Effort? Effort)
{
    public LoadedSession ToSession() => new(Kilograms, Done, Effort);
}

public static class LoadHistory
{
    /// <returns>The latest session of the exercise with a weight, or null.</returns>
    public static LastLoad? Last(IEnumerable<WorkoutRecord> newestFirst, string exerciseId)
    {
        foreach (var record in newestFirst)
        {
            var sets = record.Sets.Where(set => set.ExerciseId == exerciseId && set is { Kilograms: not null, Done: > 0 }).ToList();
            if (sets.Count > 0)
            {
                // The weight can change during a workout. The last one is what the user settled on.
                var weight = sets[^1].Kilograms!.Value;
                var final = sets.Where(set => set.Kilograms == weight).ToList();
                return new LastLoad(record.Day, weight, final.Select(set => set.Done).ToList(), final.Any(set => set.Done < set.Prescribed), record.Effort);
            }
        }

        return null;
    }
}
