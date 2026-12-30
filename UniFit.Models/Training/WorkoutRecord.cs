using UniFit.Models.Exercises;
using UniFit.Models.Goals;

namespace UniFit.Models.Training;

/// <summary>One finished workout.</summary>
public sealed class WorkoutRecord : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Day { get; set; }
    public long FinishedAtUnixSeconds { get; set; }
    public int DurationSeconds { get; set; }

    /// <summary>What the app expected for exactly these sets, before it knew the user's pace. 0 in older records.</summary>
    public int EstimatedSeconds { get; set; }

    public Guid? GoalId { get; set; }
    public string? PlanId { get; set; }

    /// <summary>How it felt. Null in workouts saved before this was recorded.</summary>
    public Effort? Effort { get; set; }

    /// <summary>True when the workout was ended early.</summary>
    public bool IsPartial { get; set; }

    /// <summary>True when this workout reached its goal. Stays true when the goal is raised or deleted later.</summary>
    public bool ReachedGoal { get; set; }

    /// <summary>The weekly target at that time, so changing it later does not rewrite the past. 0 in older records.</summary>
    public int WeeklyTarget { get; set; }

    public List<SetRecord> Sets { get; set; } = [];
}

public sealed class SetRecord
{
    public string ExerciseId { get; set; } = string.Empty;
    public MeasureUnit Unit { get; set; }
    public int Prescribed { get; set; }
    public int Done { get; set; }

    /// <summary>Weight of one implement; a pair of dumbbells counts twice. Null without a weight.</summary>
    public double? Kilograms { get; set; }
}
