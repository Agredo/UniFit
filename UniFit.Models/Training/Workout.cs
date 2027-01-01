using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;

namespace UniFit.Models.Training;

/// <summary>A workout that is ready to run.</summary>
/// <param name="PlanId">The plan it belongs to, or null for a single exercise.</param>
public sealed record Workout(string Title, IReadOnlyList<WorkoutStep> Steps, string? PlanId = null)
{
    /// <summary>Weights to choose from, by exercise id.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<LoadOption>> Loads { get; init; } = new Dictionary<string, IReadOnlyList<LoadOption>>();

    /// <summary>Several exercises in rounds, and not the sets of one exercise.</summary>
    public bool IsCircuit => Steps.Any(step => step.ExerciseId != Steps[0].ExerciseId);
}

/// <param name="Side">0 = both sides at once, 1 = first side, 2 = second side.</param>
/// <param name="IsOpenEnded">True for a test set: as many clean repetitions as possible.</param>
/// <param name="Kilograms">Weight of one implement, or null without a weight.</param>
/// <param name="IsMeasuring">True when this set shows what the user can do. The later sets follow from it.</param>
/// <param name="GoalId">The goal this set works towards, if any.</param>
/// <param name="Kind">The kind of day for that goal.</param>
/// <param name="PlannedAmount">What the plan asks for, while <paramref name="Amount"/> is only a careful first guess.</param>
public sealed record WorkoutStep(
    string ExerciseId,
    MeasureUnit Unit,
    int Amount,
    int RestAfterSeconds,
    int SetNumber,
    int SetCount,
    int Side = 0,
    bool IsOpenEnded = false,
    double? Kilograms = null,
    bool IsMeasuring = false,
    Guid? GoalId = null,
    DayKind? Kind = null,
    int? PlannedAmount = null);
