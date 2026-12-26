using System.Collections.Concurrent;
using System.Numerics;

namespace UniFit.Motion;

/// <summary>Orthographic camera around the figure. Yaw 0 = side, 90 = front, -90 = back.</summary>
public readonly record struct Camera(float Yaw, float Pitch)
{
    /// <summary>x = to the right, y = up, z = towards the viewer.</summary>
    public Vector3 Project(Vector3 point)
    {
        var (sinYaw, cosYaw) = MathF.SinCos(Yaw * MathF.PI / 180);
        var (sinPitch, cosPitch) = MathF.SinCos(Pitch * MathF.PI / 180);
        var depth = (point.Z * cosYaw) + (point.X * sinYaw);

        return new Vector3(
            (point.X * cosYaw) - (point.Z * sinYaw),
            (point.Y * cosPitch) - (depth * sinPitch),
            (depth * cosPitch) + (point.Y * sinPitch));
    }
}

/// <summary>Screen area a clip needs over its whole loop, so the figure never jumps in size.</summary>
public readonly record struct ViewBounds(float MinX, float MaxX, float MinY, float MaxY)
{
    private const float Margin = .14f;
    private const int Samples = 24;

    private static readonly ConcurrentDictionary<(string, Camera), ViewBounds> Cache = new();

    /// <summary>Cached, because every list entry asks for it again while scrolling.</summary>
    public static ViewBounds Of(MotionClip clip, Camera camera) =>
        Cache.GetOrAdd((clip.Id, camera), static (_, state) => Measure(state.clip, state.camera), (clip, camera));

    private static ViewBounds Measure(MotionClip clip, Camera camera)
    {
        var bounds = new ViewBounds(float.MaxValue, float.MinValue, 0, float.MinValue);
        for (var i = 0; i < Samples; i++)
        {
            var pose = PoseSolver.Solve(ClipSampler.Sample(clip, i / (float)Samples), clip);
            foreach (var joint in pose.Joints.Concat(WeightRig.Place(clip, pose).SelectMany(part => new[] { part.Start, part.End })))
            {
                var p = camera.Project(joint);
                bounds = new ViewBounds(
                    MathF.Min(bounds.MinX, p.X - Margin),
                    MathF.Max(bounds.MaxX, p.X + Margin),
                    MathF.Min(bounds.MinY, p.Y - .06f),
                    MathF.Max(bounds.MaxY, p.Y + Margin));
            }
        }

        return bounds;
    }
}
