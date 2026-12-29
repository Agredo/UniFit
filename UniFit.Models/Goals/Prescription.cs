using UniFit.Models.Exercises;

namespace UniFit.Models.Goals;

public enum DayKind
{
    /// <summary>One set to find the current maximum.</summary>
    Test,

    /// <summary>The sessions that move the maximum up.</summary>
    Build,

    /// <summary>Short and easy, keeps the daily habit alive while muscles recover.</summary>
    Light,

    /// <summary>One of several small sets that are spread over the day.</summary>
    Spread,

    /// <summary>The target is reached and only needs to be kept.</summary>
    Maintain,
}

/// <summary>What to do today for one goal. The weight is that of one implement, or null without one.</summary>
public sealed record Prescription(
    DayKind Kind,
    string ExerciseId,
    MeasureUnit Unit,
    int Sets,
    int Amount,
    int RestSeconds,
    int DayTotal,
    double? Kilograms = null);

/// <summary>
/// Estimated time to the target. A range, because nobody can promise a date. Both are 0 as long as nobody knows what
/// the user can do.
/// </summary>
public sealed record GoalForecast(int MinWeeks, int MaxWeeks, bool IsReached)
{
    public bool IsUnknown => !IsReached && MaxWeeks == 0;
}

public enum Effort
{
    Easy,
    Right,
    Hard,
}

public sealed record SessionOutcome(DayKind Kind, string ExerciseId, int Prescribed, IReadOnlyList<int> Sets, Effort Effort, DateOnly Day)
{
    /// <summary>The same sets with their weights.</summary>
    public IReadOnlyList<PerformedSet> Performed { get; init; } = [];

    /// <summary>What was still possible after the best set, because a measuring set stops before the maximum.</summary>
    public int Reserve { get; init; }
}
