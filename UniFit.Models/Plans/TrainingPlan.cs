using UniFit.Models.Exercises;

namespace UniFit.Models.Plans;

public enum PlanCategory
{
    Strength,
    Core,
    Legs,
    Cardio,
    Yoga,
    Pilates,
    Mobility,
}

public sealed class TrainingPlan
{
    public string Id { get; set; } = string.Empty;
    public PlanCategory Category { get; set; }
    public int Level { get; set; } = 1;
    public int Weeks { get; set; }
    public int DaysPerWeek { get; set; }
    public int WeeklyIncreasePercent { get; set; }
    public Dictionary<string, string> Name { get; set; } = [];
    public Dictionary<string, string> Summary { get; set; } = [];
    public List<PlanWorkout> Workouts { get; set; } = [];
}

public sealed class PlanWorkout
{
    public Dictionary<string, string> Name { get; set; } = [];
    public int Rounds { get; set; } = 1;
    public int RestSeconds { get; set; }
    public List<PlanItem> Items { get; set; } = [];
}

public sealed class PlanItem
{
    public string ExerciseId { get; set; } = string.Empty;

    /// <summary>Repetitions or seconds, depending on the exercise.</summary>
    public int Amount { get; set; }
}

/// <summary>The plan the user is following. At most one exists.</summary>
public sealed class ActivePlan : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PlanId { get; set; } = string.Empty;
    public int StartedDay { get; set; }
    public int CompletedWorkouts { get; set; }
    public int? LastWorkoutDay { get; set; }
}
