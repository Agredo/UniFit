namespace UniFit.Services.Guidance;

/// <summary>What the app reports to the tutorials. Tips, tours and the first steps react to these names.</summary>
public static class GuidanceEvents
{
    public const string WelcomeDone = "welcome.done";
    public const string WelcomeSkipped = "welcome.skipped";
    public const string WeightsOwned = "weights.owned";
    public const string WeightsEntered = "weights.entered";
    public const string PlanStarted = "plan.started";
    public const string GoalAdded = "goal.added";
    public const string WorkoutFinished = "workout.finished";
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
    public const string CreatePlan = "plans.create";
}
