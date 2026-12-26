using UniFit.Models.Exercises;

namespace UniFit.Motion;

public enum MuscleAnchor
{
    Lumbar,
    Thorax,
    Upper,
    Fore,
    Thigh,
    Shin,
}

/// <summary>
/// Where a muscle sits on the skeleton. <see cref="Start"/> and <see cref="End"/> are fractions of the
/// segment, the other values are metres. Limb and paired trunk muscles are mirrored to the left side.
/// </summary>
public sealed class MuscleShape
{
    public Muscle Muscle { get; set; }
    public MuscleAnchor Segment { get; set; }
    public float Start { get; set; }
    public float End { get; set; }
    public float Front { get; set; }
    public float LateralStart { get; set; }
    public float LateralEnd { get; set; }
    public float Radius { get; set; }
}
