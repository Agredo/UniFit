namespace UniFit.Services.Guidance;

/// <summary>What the app reports to the tutorials. Tips, tours and the first steps react to these names.</summary>
public static class GuidanceEvents
{
    public const string WelcomeDone = "welcome.done";
    public const string WelcomeSkipped = "welcome.skipped";
    public const string WeightsOwned = "weights.owned";
    public const string WeightsEntered = "weights.entered";
    public const string PlanStarted = "plan.started";
    public const string WorkoutFinished = "workout.finished";

    /// <summary>A workout in rounds has reached its first set.</summary>
    public const string CircuitStarted = "circuit.started";

    /// <summary>One of its exercises trains one side after the other.</summary>
    public const string SidesPlanned = "sides.planned";
    public const string ExerciseOpened = "exercise.opened";
    public const string ExerciseRead = "exercise.read";
}

/// <summary>Names of the elements that can be highlighted. The pages use the same names.</summary>
public static class GuidanceTargets
{
    public const string Week = "today.week";
    public const string Plan = "today.plan";
    public const string AddGoal = "today.add-goal";
    public const string Read = "exercise.read";
    public const string Round = "workout.round";
    public const string CreatePlan = "plans.create";
}
