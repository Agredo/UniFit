using System.Numerics;

namespace UniFit.Motion;

/// <summary>
/// Moves the 3D model (assets/figure/unifit-figure.glb). Its bones are named like <see cref="Segment"/>
/// and are not nested, so a renderer can hand every matrix straight to the bone of the same name.
/// </summary>
public static class FigureRig
{
    /// <summary>
    /// World matrix of a bone for row vectors, as in System.Numerics. The y axis runs along the segment,
    /// the z axis is its front, the origin is the joint it starts at.
    /// </summary>
    public static Matrix4x4 BoneOf(SkeletonPose pose, Segment segment)
    {
        var (direction, front) = pose[segment];
        var y = Vector3.Normalize(direction);
        var z = Vector3.Normalize(front - (y * Vector3.Dot(front, y)));
        var x = Vector3.Cross(y, z);
        var origin = pose[SkeletonPose.OriginOf(segment)];

        return new Matrix4x4(
            x.X, x.Y, x.Z, 0,
            y.X, y.Y, y.Z, 0,
            z.X, z.Y, z.Z, 0,
            origin.X, origin.Y, origin.Z, 1);
    }
}
