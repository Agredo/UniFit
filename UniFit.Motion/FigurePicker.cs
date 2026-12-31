using System.Numerics;
using UniFit.Models.Exercises;

namespace UniFit.Motion;

/// <summary>Finds the muscle of the 3D figure that a line of sight meets first. Uses the triangles that are drawn.</summary>
public sealed class FigurePicker
{
    /// <summary>How far next to a muscle a tap still counts, in metres. In between there is skin.</summary>
    private const float Reach = .05f;

    private const int BonesPerVertex = 4;

    private readonly GlbFile figure;
    private readonly IReadOnlyList<GlbPart> parts;
    private readonly Muscle?[] muscles;

    public FigurePicker(GlbFile figure)
    {
        this.figure = figure;
        parts = figure.Meshes[0];
        muscles = [.. figure.Materials.Select(material => Enum.TryParse<Muscle>(material.Name, out var muscle) ? muscle : (Muscle?)null)];
    }

    /// <param name="eye">Where the look starts.</param>
    /// <param name="direction">Where it goes, with length 1.</param>
    /// <param name="bones">The posed figure, see <see cref="FigureRig.Place"/>.</param>
    /// <returns>Null when the look meets no muscle.</returns>
    public Muscle? At(Vector3 eye, Vector3 direction, IEnumerable<(string Bone, Matrix4x4 World)> bones)
    {
        var worlds = bones.ToDictionary(bone => bone.Bone, bone => bone.World);
        var skin = figure.Bones.Select((bone, i) => figure.InverseBindMatrices[i] * worlds[bone.Name]).ToArray();
        var posed = parts.Select(part => Pose(part, skin)).ToList();

        var nearest = float.MaxValue;
        var hit = -1;
        for (var i = 0; i < parts.Count; i++)
        {
            var (points, indices) = (posed[i], parts[i].Indices);
            for (var corner = 0; corner < indices.Length; corner += 3)
            {
                if (Meet(eye, direction, points[indices[corner]], points[indices[corner + 1]], points[indices[corner + 2]]) is { } distance && distance < nearest)
                {
                    (nearest, hit) = (distance, i);
                }
            }
        }

        if (hit < 0)
        {
            return null;
        }

        return muscles[parts[hit].Material] ?? NextTo(eye + (direction * nearest), posed);
    }

    private Muscle? NextTo(Vector3 place, List<Vector3[]> posed)
    {
        Muscle? closest = null;
        var distance = Reach;
        for (var i = 0; i < parts.Count; i++)
        {
            if (muscles[parts[i].Material] is { } muscle && posed[i].Min(point => Vector3.Distance(point, place)) is var away && away < distance)
            {
                (closest, distance) = (muscle, away);
            }
        }

        return closest;
    }

    private static Vector3[] Pose(GlbPart part, Matrix4x4[] skin)
    {
        var points = new Vector3[part.Positions.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var point = Vector3.Zero;
            for (var bone = 0; bone < BonesPerVertex; bone++)
            {
                point += Vector3.Transform(part.Positions[i], skin[part.Joints[(i * BonesPerVertex) + bone]]) * part.Weights[i][bone];
            }

            points[i] = point;
        }

        return points;
    }

    /// <summary>Distance to a triangle along the look (Möller and Trumbore), or null.</summary>
    private static float? Meet(Vector3 eye, Vector3 direction, Vector3 a, Vector3 b, Vector3 c)
    {
        const float Tiny = 1e-9f;
        var (toB, toC) = (b - a, c - a);
        var across = Vector3.Cross(direction, toC);
        var slope = Vector3.Dot(toB, across);
        if (MathF.Abs(slope) < Tiny)
        {
            return null;
        }

        var toEye = eye - a;
        var u = Vector3.Dot(toEye, across) / slope;
        var turned = Vector3.Cross(toEye, toB);
        var v = Vector3.Dot(direction, turned) / slope;
        var distance = Vector3.Dot(toC, turned) / slope;
        return u >= 0 && v >= 0 && u + v <= 1 && distance > 0 ? distance : null;
    }
}
