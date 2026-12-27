namespace UniFit.Models.Goals;

public enum GoalPace
{
    /// <summary>Best chance of getting there: moderate sets, easy days in between.</summary>
    Reliable,

    /// <summary>As fast as sensible: more sets, closer to the current maximum.</summary>
    Fast,
}

public enum GoalStyle
{
    /// <summary>The target has to be done in one go.</summary>
    SingleSet,

    /// <summary>The target may be split into small sets over the day.</summary>
    Distributed,
}

/// <summary>A target such as "50 sit-ups" or "10 lunges with 2 × 15 kg". Days are stored as <see cref="DateOnly.DayNumber"/>.</summary>
public sealed class Goal : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string ExerciseId { get; set; } = string.Empty;
    public int Target { get; set; }

    /// <summary>Weight of one implement for the target, or null without a weight.</summary>
    public double? TargetKilograms { get; set; }

    public GoalPace Pace { get; set; }
    public GoalStyle Style { get; set; }
    public int CreatedDay { get; set; }

    /// <summary>What the user could do in one clean set when the goal was created.</summary>
    public int StartMax { get; set; }

    /// <summary>The weight <see cref="StartMax"/> was done with. 0 without a weight.</summary>
    public double StartKilograms { get; set; }

    /// <summary>The variation that is trained right now; may be easier than the target exercise.</summary>
    public string TrainingExerciseId { get; set; } = string.Empty;

    /// <summary>Estimated clean maximum in <see cref="TrainingExerciseId"/>. Fractional on purpose.</summary>
    public double EstimatedMax { get; set; }

    /// <summary>Best clean set of the target exercise itself.</summary>
    public int BestSet { get; set; }

    /// <summary>The weight of <see cref="BestSet"/>. 0 without a weight.</summary>
    public double BestKilograms { get; set; }

    public int BuildSessionsSinceTest { get; set; }
    public bool TestDue { get; set; }
    public int? LastBuildDay { get; set; }

    /// <summary>Last known maximum of the easier variation, used when stepping back down.</summary>
    public double EasierMax { get; set; }

    /// <summary>Maximum of the easier variation at which the harder one is tried.</summary>
    public int StepUpAt { get; set; }

    public int? ReachedDay { get; set; }
}
