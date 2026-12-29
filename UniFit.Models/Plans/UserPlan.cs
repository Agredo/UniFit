namespace UniFit.Models.Plans;

/// <summary>A plan the user built. Wraps the same type as the built-in plans, so everything can run both.</summary>
public sealed class UserPlan : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TrainingPlan Plan { get; set; } = new();
}

/// <summary>What a suggested plan should look like.</summary>
/// <param name="UseWeights">Prefers exercises with the weights at home.</param>
public sealed record PlanWish(PlanCategory Focus, int Level, int DaysPerWeek, int MinutesPerWorkout, bool UseWeights = false)
{
    /// <summary>Further focuses, at most two make sense.</summary>
    public IReadOnlyList<PlanCategory> MoreFocuses { get; init; } = [];

    /// <summary>The exercises of the user's goals. Every workout trains them first.</summary>
    public IReadOnlyList<string> GoalExerciseIds { get; init; } = [];
}
