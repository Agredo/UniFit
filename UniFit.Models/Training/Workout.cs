using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;

namespace UniFit.Models.Training;

/// <summary>A workout that is ready to run, no matter whether it came from a goal or a plan.</summary>
public sealed record Workout(string Title, IReadOnlyList<WorkoutStep> Steps, Guid? GoalId = null, DayKind? Kind = null, string? PlanId = null)
{
    /// <summary>Weights to choose from, by exercise id.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<LoadOption>> Loads { get; init; } = new Dictionary<string, IReadOnlyList<LoadOption>>();
}

/// <param name="Side">0 = both sides at once, 1 = first side, 2 = second side.</param>
/// <param name="IsOpenEnded">True for a test set: as many clean repetitions as possible.</param>
/// <param name="Kilograms">Weight of one implement, or null without a weight.</param>
public sealed record WorkoutStep(
    string ExerciseId,
    MeasureUnit Unit,
    int Amount,
    int RestAfterSeconds,
    int SetNumber,
    int SetCount,
    int Side = 0,
    bool IsOpenEnded = false,
    double? Kilograms = null);
