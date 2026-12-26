using UniFit.Models.Exercises;

namespace UniFit.Models.Training;

/// <summary>One finished workout.</summary>
public sealed class WorkoutRecord : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Day { get; set; }
    public long FinishedAtUnixSeconds { get; set; }
    public int DurationSeconds { get; set; }
    public Guid? GoalId { get; set; }
    public string? PlanId { get; set; }
    public List<SetRecord> Sets { get; set; } = [];
}

public sealed class SetRecord
{
    public string ExerciseId { get; set; } = string.Empty;
    public MeasureUnit Unit { get; set; }
    public int Prescribed { get; set; }
    public int Done { get; set; }
}
