using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Motion;
using Xunit;

namespace UniFit.Tests;

/// <summary>Keeps the 3D model, the skeleton and the muscle list in step.</summary>
public class FigureModelTests
{
    private const float Tolerance = .0005f;
    private readonly ContentCatalog content = new();

    [Fact]
    public void Model_has_a_material_for_every_muscle()
    {
        var names = Names(ReadModel(), "materials");
        Assert.All(Enum.GetNames<Muscle>(), muscle => Assert.Contains(muscle, names));
    }

    [Fact]
    public void Model_has_a_bone_for_every_segment()
    {
        var model = ReadModel();
        var nodes = Names(model, "nodes");
        var bones = model.GetProperty("skins")[0].GetProperty("joints").EnumerateArray().Select(joint => nodes[joint.GetInt32()]);
        Assert.Equal(Enum.GetNames<Segment>().Order(), bones.Order());
    }

    [Theory]
    [InlineData(Segment.Lumbar, Segment.Thorax)]
    [InlineData(Segment.Thorax, Segment.Head)]
    [InlineData(Segment.UpperArmR, Segment.ForearmR)]
    [InlineData(Segment.ForearmL, Segment.HandL)]
    [InlineData(Segment.ThighL, Segment.ShinL)]
    [InlineData(Segment.ShinR, Segment.FootR)]
    public void Model_has_the_proportions_of_the_skeleton(Segment segment, Segment next)
    {
        var bones = BindPose();
        var end = Vector3.Transform(new Vector3(0, Proportions.LengthOf(segment), 0), bones[segment]);
        Assert.True(Vector3.Distance(end, bones[next].Translation) < Tolerance, $"{segment} does not end at {next}.");
    }

    [Fact]
    public void Bones_stay_rigid_and_connected_in_every_exercise()
    {
        foreach (var clip in content.Clips)
        {
            for (var phase = 0f; phase < 1; phase += .1f)
            {
                var pose = PoseSolver.Solve(ClipSampler.Sample(clip, phase), clip);
                foreach (var segment in Enum.GetValues<Segment>())
                {
                    Assert.Equal(1, FigureRig.BoneOf(pose, segment).GetDeterminant(), .001f);
                }

                AssertReaches(pose, Segment.ForearmR, Joint.WristR);
                AssertReaches(pose, Segment.HandL, Joint.HandTipL);
                AssertReaches(pose, Segment.ShinL, Joint.AnkleL);
                AssertReaches(pose, Segment.FootR, Joint.ToeR);
            }
        }
    }

    [Theory]
    [InlineData(Segment.HandR, 1)]
    [InlineData(Segment.HandL, -1)]
    public void Palms_lie_on_the_floor_in_a_pushup(Segment hand, int side)
    {
        var clip = content.Find("pushup")!;
        var (direction, thumb) = PoseSolver.Solve(clip.Keys[0], clip)[hand];
        Assert.True((Vector3.Cross(thumb, direction) * side).Y < -.99f);
    }

    private static void AssertReaches(SkeletonPose pose, Segment segment, Joint joint)
    {
        var end = Vector3.Transform(new Vector3(0, Proportions.LengthOf(segment), 0), FigureRig.BoneOf(pose, segment));
        Assert.True(Vector3.Distance(end, pose[joint]) < .002f, $"{segment} misses {joint}.");
    }

    private static Dictionary<Segment, Matrix4x4> BindPose() =>
        ReadModel().GetProperty("nodes").EnumerateArray()
            .Where(node => node.TryGetProperty("rotation", out _))
            .ToDictionary(
                node => Enum.Parse<Segment>(node.GetProperty("name").GetString()!),
                node =>
                {
                    var r = Floats(node, "rotation");
                    var t = Floats(node, "translation");
                    return Matrix4x4.CreateFromQuaternion(new Quaternion(r[0], r[1], r[2], r[3]))
                        * Matrix4x4.CreateTranslation(t[0], t[1], t[2]);
                });

    private static float[] Floats(JsonElement node, string name) =>
        node.GetProperty(name).EnumerateArray().Select(value => value.GetSingle()).ToArray();

    private static List<string> Names(JsonElement model, string list) =>
        model.GetProperty(list).EnumerateArray().Select(item => item.GetProperty("name").GetString()!).ToList();

    /// <summary>The JSON part of the GLB file: it follows the 12 byte header and its own 8 byte header.</summary>
    private static JsonElement ReadModel()
    {
        using var stream = typeof(FigureModelTests).Assembly.GetManifestResourceStream("unifit-figure.glb")!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        using var document = JsonDocument.Parse(bytes.AsMemory(20, length));
        return document.RootElement.Clone();
    }
}
