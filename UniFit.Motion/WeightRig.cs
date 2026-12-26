using System.Numerics;

namespace UniFit.Motion;

public enum HeldKind
{
    /// <summary>One dumbbell in each hand.</summary>
    Dumbbells,

    /// <summary>One dumbbell in the right hand or between both.</summary>
    Dumbbell,
    Barbell,
    CurlBar,
    Kettlebell,
}

/// <summary>What the figure holds during a clip.</summary>
public sealed class HeldWeight
{
    public HeldKind Kind { get; set; }

    /// <summary>True when only the right hand holds it.</summary>
    public bool OneHand { get; set; }

    /// <summary>Direction of the bar in the scene. Null lets it continue the forearm.</summary>
    public float[]? Axis { get; set; }
}

public enum WeightPartKind
{
    Rod,
    Disc,
    Ball,
}

/// <summary>A simple solid. A 2D renderer projects it, a 3D renderer can build a cylinder or sphere from it.</summary>
/// <param name="Start">One end of the axis, for a ball its center.</param>
/// <param name="End">The other end of the axis.</param>
public readonly record struct WeightPart(WeightPartKind Kind, Vector3 Start, Vector3 End, float Radius)
{
    public Vector3 Center => (Start + End) / 2;
}

/// <summary>Places the weights of a clip into the hands of a solved pose.</summary>
public static class WeightRig
{
    private readonly record struct Shape(float RodHalf, float RodRadius, float DiscFrom, float DiscTo, float DiscRadius);

    private static readonly Shape DumbbellShape = new(.07f, .014f, .055f, .105f, .052f);
    private static readonly Shape BarbellShape = new(.78f, .012f, .60f, .66f, .17f);
    private static readonly Shape CurlBarShape = new(.56f, .012f, .39f, .44f, .12f);

    public static IReadOnlyList<WeightPart> Place(MotionClip clip, SkeletonPose pose)
    {
        if (clip.Held is not { } held)
        {
            return [];
        }

        var right = (Hand(pose, Joint.WristR, Joint.HandTipR), pose[Segment.ForearmR].Direction);
        var left = (Hand(pose, Joint.WristL, Joint.HandTipL), pose[Segment.ForearmL].Direction);
        var parts = new List<WeightPart>();
        if (held.Kind == HeldKind.Dumbbells)
        {
            Add(parts, held, DumbbellShape, right.Item1, right.Direction);
            Add(parts, held, DumbbellShape, left.Item1, left.Direction);
            return parts;
        }

        var (center, forearm) = held.OneHand ? right : ((right.Item1 + left.Item1) / 2, Vector3.Normalize(right.Direction + left.Direction));
        switch (held.Kind)
        {
            case HeldKind.Kettlebell:
                var axis = AxisOf(held, forearm);
                parts.Add(new WeightPart(WeightPartKind.Rod, center + (axis * .02f), center + (axis * .12f), .03f));
                parts.Add(new WeightPart(WeightPartKind.Ball, center + (axis * .17f), center + (axis * .17f), .085f));
                break;
            case HeldKind.Barbell:
                Add(parts, held, BarbellShape, center, forearm);
                break;
            case HeldKind.CurlBar:
                Add(parts, held, CurlBarShape, center, forearm);
                break;
            default:
                Add(parts, held, DumbbellShape, center, forearm);
                break;
        }

        return parts;
    }

    private static void Add(List<WeightPart> parts, HeldWeight held, Shape shape, Vector3 center, Vector3 forearm)
    {
        var axis = AxisOf(held, forearm);
        parts.Add(new WeightPart(WeightPartKind.Rod, center - (axis * shape.RodHalf), center + (axis * shape.RodHalf), shape.RodRadius));
        parts.Add(new WeightPart(WeightPartKind.Disc, center + (axis * shape.DiscFrom), center + (axis * shape.DiscTo), shape.DiscRadius));
        parts.Add(new WeightPart(WeightPartKind.Disc, center - (axis * shape.DiscTo), center - (axis * shape.DiscFrom), shape.DiscRadius));
    }

    private static Vector3 AxisOf(HeldWeight held, Vector3 forearm) =>
        held.Axis is [var x, var y, var z] ? Vector3.Normalize(new Vector3(x, y, z)) : forearm;

    private static Vector3 Hand(SkeletonPose pose, Joint wrist, Joint tip) => (pose[wrist] + pose[tip]) / 2;
}
