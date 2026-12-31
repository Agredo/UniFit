using System.Numerics;
using UniFit.Models.Exercises;

namespace UniFit.Motion;

/// <summary>A muscle on the posed body: a rounded stripe from <see cref="Start"/> to <see cref="End"/>.</summary>
/// <param name="Offset">From the bone to the muscle, which tells the side of the body it lies on.</param>
public readonly record struct PlacedMuscle(Muscle Muscle, Segment Segment, Vector3 Start, Vector3 End, float Radius, Vector3 Offset)
{
    private const float HiddenDepth = -.02f;

    /// <summary>False on the far side of the body.</summary>
    public bool IsVisibleTo(Camera camera) => camera.Project(Offset).Z >= HiddenDepth;
}

/// <summary>Puts the muscles of the flat figure on its skeleton, to paint them and to find the one under a finger.</summary>
public static class MuscleRig
{
    /// <summary>How far next to a muscle a tap still counts, in metres. Some muscles are thinner than a finger.</summary>
    private const float Reach = .05f;

    private static readonly (Segment Segment, MuscleAnchor Anchor, int Side)[] Places =
    [
        (Segment.Lumbar, MuscleAnchor.Lumbar, 0),
        (Segment.Thorax, MuscleAnchor.Thorax, 0),
        (Segment.UpperArmR, MuscleAnchor.Upper, 1),
        (Segment.UpperArmL, MuscleAnchor.Upper, -1),
        (Segment.ForearmR, MuscleAnchor.Fore, 1),
        (Segment.ForearmL, MuscleAnchor.Fore, -1),
        (Segment.ThighR, MuscleAnchor.Thigh, 1),
        (Segment.ThighL, MuscleAnchor.Thigh, -1),
        (Segment.ShinR, MuscleAnchor.Shin, 1),
        (Segment.ShinL, MuscleAnchor.Shin, -1),
    ];

    public static IReadOnlyList<PlacedMuscle> Place(SkeletonPose pose, IReadOnlyList<MuscleShape> shapes)
    {
        var placed = new List<PlacedMuscle>();
        foreach (var (segment, anchor, side) in Places)
        {
            foreach (var shape in shapes.Where(shape => shape.Segment == anchor))
            {
                placed.Add(Place(pose, segment, shape, side == 0 ? 1 : side));

                // On the trunk one entry stands for both sides.
                if (side == 0 && shape.LateralEnd != 0)
                {
                    placed.Add(Place(pose, segment, shape, -1));
                }
            }
        }

        return placed;
    }

    /// <param name="muscles">All muscles of the figure.</param>
    /// <param name="camera">The camera the figure is drawn with.</param>
    /// <param name="point">Where it was tapped, in metres on the picture.</param>
    /// <returns>The muscle at that point or right next to it, or null.</returns>
    public static Muscle? At(IEnumerable<PlacedMuscle> muscles, Camera camera, Vector2 point)
    {
        PlacedMuscle? best = null;
        var bestDistance = Reach;
        foreach (var muscle in muscles.Where(muscle => muscle.IsVisibleTo(camera)))
        {
            var distance = DistanceTo(muscle, camera, point);
            if (distance < bestDistance)
            {
                (best, bestDistance) = (muscle, distance);
            }
        }

        return best?.Muscle;
    }

    /// <summary>Outside the distance to the edge. Inside below zero, down to -1 in the middle, whatever the size of the muscle.</summary>
    private static float DistanceTo(PlacedMuscle muscle, Camera camera, Vector2 point)
    {
        var (start, end) = (Flat(camera.Project(muscle.Start)), Flat(camera.Project(muscle.End)));
        var along = end - start;
        var share = along == Vector2.Zero ? 0 : Math.Clamp(Vector2.Dot(point - start, along) / along.LengthSquared(), 0, 1);
        var distance = Vector2.Distance(point, start + (along * share));
        return distance <= muscle.Radius ? (distance / muscle.Radius) - 1 : distance - muscle.Radius;
    }

    private static Vector2 Flat(Vector3 projected) => new(projected.X, projected.Y);

    private static PlacedMuscle Place(SkeletonPose pose, Segment segment, MuscleShape shape, int side)
    {
        var (direction, front) = pose[segment];
        var origin = pose[SkeletonPose.OriginOf(segment)];
        var length = Proportions.LengthOf(segment);

        // Limbs take left and right from the hips, their own bend direction may point anywhere.
        var body = shape.Segment is MuscleAnchor.Lumbar or MuscleAnchor.Thorax ? pose[segment] : pose[Segment.Lumbar];
        var right = Vector3.Cross(body.Front, body.Direction) * side;
        return new PlacedMuscle(
            shape.Muscle,
            segment,
            origin + (direction * (shape.Start * length)) + (front * shape.Front) + (right * shape.LateralStart),
            origin + (direction * (shape.End * length)) + (front * shape.Front) + (right * shape.LateralEnd),
            shape.Radius,
            (front * shape.Front) + (right * ((shape.LateralStart + shape.LateralEnd) / 2)));
    }
}
