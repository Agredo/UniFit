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

    /// <summary>0 = the user wants exactly these numbers. Otherwise they follow what the user can do.</summary>
    public int WeeklyIncreasePercent { get; set; }
    public Dictionary<string, string> Name { get; set; } = [];
    public Dictionary<string, string> Summary { get; set; } = [];
    public List<PlanWorkout> Workouts { get; set; } = [];

    public bool IsAdaptive() => WeeklyIncreasePercent > 0;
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

    /// <summary>
    /// Repetitions or seconds, depending on the exercise. Only a first guess: what the user has done, entered or
    /// shown in the first workout counts more.
    /// </summary>
    public int Amount { get; set; }

    /// <summary>What the user says works in one clean set, or null.</summary>
    public int? KnownMax { get; set; }

    /// <summary>
    /// The weight of <see cref="KnownMax"/>. Without a maximum it is the weight the user wants to begin with.
    /// </summary>
    public double? KnownKilograms { get; set; }

    /// <summary>The day it was entered. A later workout counts more.</summary>
    public int? KnownDay { get; set; }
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
