using UniFit.Models.Training;

namespace UniFit.Services.Gamification;

/// <summary>Everything achievements may look at.</summary>
/// <param name="Records">All workouts, oldest first.</param>
/// <param name="BestWeekStreak">Longest run of weeks with the weekly target reached.</param>
/// <param name="Catalog">Exercise lookup.</param>
public sealed record AchievementContext(
    IReadOnlyList<WorkoutRecord> Records,
    int BestWeekStreak,
    Exercises.IExerciseService Catalog);

/// <summary>
/// A badge with one or more tiers. It is calculated from the history every time, so nothing can get
/// out of step. A new badge is one more entry in <see cref="Achievements.All"/> plus its texts.
/// </summary>
/// <param name="Id">Also the key of the texts.</param>
/// <param name="Tiers">Values needed per tier, ascending.</param>
/// <param name="Measure">The current value.</param>
public sealed record Achievement(string Id, IReadOnlyList<int> Tiers, Func<AchievementContext, int> Measure);

/// <param name="Tier">Reached tiers; 0 means not earned yet.</param>
public sealed record AchievementState(string Id, int Tier, IReadOnlyList<int> Tiers, int Value)
{
    public bool IsComplete => Tier == Tiers.Count;

    /// <summary>The value to reach next, or the last one when everything is done.</summary>
    public int Target => Tiers[Math.Min(Tier, Tiers.Count - 1)];
}
