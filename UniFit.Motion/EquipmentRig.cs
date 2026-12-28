using System.Numerics;

namespace UniFit.Motion;

/// <summary>A model of assets/figure/unifit-equipment.glb and where it stands. The matrix is for row vectors.</summary>
public readonly record struct EquipmentPlacement(string Model, Matrix4x4 World);

/// <summary>Places the 3D weights and the furniture of a clip.</summary>
public static class EquipmentRig
{
    // The middle of a closed hand, seen from the wrist: towards the palm and along the hand.
    private const float GripDepth = .024f;
    private const float GripAlong = .078f;

    // Sizes the models are built in, in metres.
    private const float BenchLength = 1.04f;
    private const float BoxLength = .46f;
    private const float SeatHeight = .4f;
    private const float PullUpBarHeight = 2.1f;

    public static IReadOnlyList<EquipmentPlacement> Place(MotionClip clip, SkeletonPose pose)
    {
        var handR = FigureRig.BoneOf(pose, Segment.HandR);
        var handL = FigureRig.BoneOf(pose, Segment.HandL);
        var right = Vector3.Transform(new Vector3(-GripDepth, GripAlong, 0), handR);
        var left = Vector3.Transform(new Vector3(GripDepth, GripAlong, 0), handL);
        var middle = (right + left) / 2;

        var placements = clip.Props.Select(prop => PlaceProp(prop, middle)).ToList();
        if (clip.Held is not { } held)
        {
            return placements;
        }

        if (held.Kind == HeldKind.Dumbbells || held.OneHand)
        {
            // A single weight follows the hand, its bar runs from the little finger to the thumb.
            placements.Add(Held("Dumbbell", right, pose[Segment.HandR].Front));
            if (!held.OneHand)
            {
                placements.Add(Held("Dumbbell", left, pose[Segment.HandL].Front));
            }

            return placements;
        }

        var axis = held.Axis is [var x, var y, var z]
            ? new Vector3(x, y, z)
            : pose[Segment.ForearmR].Direction + pose[Segment.ForearmL].Direction;
        placements.Add(Held(held.Kind.ToString(), middle, axis));
        return placements;
    }

    private static EquipmentPlacement Held(string model, Vector3 center, Vector3 axis)
    {
        axis = Vector3.Normalize(axis);
        return new EquipmentPlacement(model, FigureRig.Along(center, axis, MathF.Abs(axis.X) < .9f ? Vector3.UnitX : Vector3.UnitY));
    }

    private static EquipmentPlacement PlaceProp(MotionProp prop, Vector3 hands)
    {
        switch (prop.Type)
        {
            case "bar":
                // It runs through the closed hands, which hang a little above or below the bar of the clip.
                return new EquipmentPlacement("PullUpBar",
                    Matrix4x4.CreateScale(1, hands.Y / PullUpBarHeight, 1) * Matrix4x4.CreateTranslation(hands.X, 0, 0));
            case "bench":
                var isLong = prop.Length > (BenchLength + BoxLength) / 2;
                return new EquipmentPlacement(isLong ? "Bench" : "Box",
                    Matrix4x4.CreateScale(prop.Length / (isLong ? BenchLength : BoxLength), prop.Y / SeatHeight, 1)
                    * Matrix4x4.CreateTranslation(prop.X, 0, 0));
            default:
                // The wall model grows to the front, so behind the figure it is turned around.
                var turn = prop.X < 0 ? MathF.PI : 0;
                return new EquipmentPlacement("Wall", Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(prop.X, 0, 0));
        }
    }
}
