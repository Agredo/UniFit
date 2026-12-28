using System.Numerics;

namespace UniFit.Motion;

/// <summary>
/// Moves the 3D figures (assets/figure). Their bones are named like <see cref="Segment"/>, plus two for the
/// fingers of each hand. No bone is nested, so a renderer can hand every matrix straight to the bone of that name.
/// All matrices are for row vectors, as in System.Numerics.
/// </summary>
public static class FigureRig
{
    // Distances along the hand and the bend at each of the two joints. The same numbers as in tools/figure3d/rig.py.
    private const float Knuckles = .083f;
    private const float FingerLength = .038f;
    private const float FingerBend = 88 * MathF.PI / 180;

    private static readonly Segment[] Segments = Enum.GetValues<Segment>();
    private static readonly string[] SegmentNames = Enum.GetNames<Segment>();

    /// <summary>World matrices of all bones. The hands close around whatever the clip lets them hold.</summary>
    public static IEnumerable<(string Bone, Matrix4x4 World)> Place(MotionClip clip, SkeletonPose pose)
    {
        for (var i = 0; i < Segments.Length; i++)
        {
            yield return (SegmentNames[i], BoneOf(pose, Segments[i]));
        }

        foreach (var isRight in new[] { true, false })
        {
            var bend = clip.GripsWith(isRight) ? FingerBend * (isRight ? 1 : -1) : 0;
            var fingers = Bent(Knuckles, bend) * BoneOf(pose, isRight ? Segment.HandR : Segment.HandL);
            yield return (isRight ? "FingersR" : "FingersL", fingers);
            yield return (isRight ? "FingerTipsR" : "FingerTipsL", Bent(FingerLength, bend) * fingers);
        }
    }

    /// <summary>
    /// World matrix of one segment. The y axis runs along it, the z axis is its front, the origin is the
    /// joint it starts at.
    /// </summary>
    public static Matrix4x4 BoneOf(SkeletonPose pose, Segment segment) =>
        Along(pose[SkeletonPose.OriginOf(segment)], pose[segment].Direction, pose[segment].Front);

    /// <summary>A frame at <paramref name="origin"/> with y along the direction and z as close to the front as possible.</summary>
    internal static Matrix4x4 Along(Vector3 origin, Vector3 direction, Vector3 front)
    {
        var y = Vector3.Normalize(direction);
        var z = Vector3.Normalize(front - (y * Vector3.Dot(front, y)));
        var x = Vector3.Cross(y, z);

        return new Matrix4x4(
            x.X, x.Y, x.Z, 0,
            y.X, y.Y, y.Z, 0,
            z.X, z.Y, z.Z, 0,
            origin.X, origin.Y, origin.Z, 1);
    }

    private static Matrix4x4 Bent(float along, float angle) =>
        Matrix4x4.CreateRotationZ(angle) * Matrix4x4.CreateTranslation(0, along, 0);
}
