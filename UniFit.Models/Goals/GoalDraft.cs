namespace UniFit.Models.Goals;

/// <summary>What the user enters for a new goal.</summary>
/// <param name="ExerciseId">The exercise the goal is about.</param>
/// <param name="Target">Repetitions or seconds in one set, per side for one-sided exercises.</param>
/// <param name="CurrentMax">What works today in one clean set.</param>
/// <param name="Pace">How hard the training may be.</param>
/// <param name="Style">Ignored for goals with a weight, there a single set counts.</param>
/// <param name="TargetKilograms">Weight of one implement. Needed for exercises with a weight.</param>
/// <param name="CurrentKilograms">The weight <paramref name="CurrentMax"/> was done with.</param>
public sealed record GoalDraft(
    string ExerciseId,
    int Target,
    int CurrentMax,
    GoalPace Pace = GoalPace.Reliable,
    GoalStyle Style = GoalStyle.SingleSet,
    double? TargetKilograms = null,
    double? CurrentKilograms = null)
{
    /// <summary>The user does not know what works today. The first workout measures it.</summary>
    public bool IsUnknown { get; init; }
}

/// <summary>One finished set. For one-sided exercises both sides together, the weaker one counts.</summary>
public sealed record PerformedSet(int Amount, double? Kilograms);
