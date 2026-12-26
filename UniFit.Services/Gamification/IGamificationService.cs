using UniFit.Services.Statistics;

namespace UniFit.Services.Gamification;

public sealed record PlayerStatus(
    int Points,
    int Level,
    int LevelStart,
    int NextLevelStart,
    int DaysThisWeek,
    int WeeklyTarget,
    int WeekStreak,
    IReadOnlyList<AchievementState> Achievements);

/// <summary>What a workout brought.</summary>
/// <param name="Points">New points; 0 when the daily maximum was already reached.</param>
/// <param name="NewLevel">The level that was reached, or null.</param>
/// <param name="Achievements">Badges that gained a tier.</param>
/// <param name="Bests">New personal bests.</param>
/// <param name="ReachedWeeklyTarget">True when this workout completed the weekly target.</param>
public sealed record WorkoutReward(
    int Points,
    int? NewLevel,
    IReadOnlyList<AchievementState> Achievements,
    IReadOnlyList<PersonalBest> Bests,
    bool ReachedWeeklyTarget)
{
    public bool IsSpecial => NewLevel is not null || Achievements.Count > 0 || Bests.Count > 0 || ReachedWeeklyTarget;
}

public interface IGamificationService
{
    Task<PlayerStatus> GetStatusAsync();

    WorkoutReward Compare(PlayerStatus before, PlayerStatus after, IReadOnlyList<PersonalBest> newBests);
}
