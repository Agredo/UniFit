using System.Numerics;
using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Motion;
using Xunit;

namespace UniFit.Tests;

/// <summary>Keeps the 3D models, the skeleton, the muscle list and the clips in step.</summary>
public class FigureModelTests
{
    private const string Male = "unifit-figure-male.glb";
    private const string Female = "unifit-figure-female.glb";
    private const string Equipment = "unifit-equipment.glb";
    private const float Tolerance = .0005f;

    private readonly ContentCatalog content = new();

    [Theory]
    [InlineData(Male)]
    [InlineData(Female)]
    public void Figure_has_a_material_for_every_muscle(string file)
    {
        var names = Load(file).Materials.Select(material => material.Name).ToList();
        Assert.All(Enum.GetNames<Muscle>(), muscle => Assert.Contains(muscle, names));
    }

    [Theory]
    [InlineData(Male)]
    [InlineData(Female)]
    public void Figure_has_exactly_the_bones_of_the_rig(string file)
    {
        var clip = content.Find("pushup")!;
        var rig = FigureRig.Place(clip, PoseSolver.Solve(clip.Keys[0], clip)).Select(bone => bone.Bone);
        Assert.Equal(rig.Order(), Load(file).Bones.Select(bone => bone.Name).Order());
    }

    [Theory]
    [InlineData(Male)]
    [InlineData(Female)]
    public void Figure_has_the_proportions_of_the_skeleton(string file)
    {
        var model = Load(file);
        var bones = model.Bones.ToDictionary(
            bone => bone.Name,
            bone => Matrix4x4.CreateFromQuaternion(bone.Rotation) * Matrix4x4.CreateTranslation(bone.Translation));

        foreach (var (segment, next) in new[]
        {
            (Segment.Lumbar, Segment.Thorax), (Segment.Thorax, Segment.Head),
            (Segment.UpperArmR, Segment.ForearmR), (Segment.ForearmL, Segment.HandL),
            (Segment.ThighL, Segment.ShinL), (Segment.ShinR, Segment.FootR),
        })
        {
            var end = Vector3.Transform(new Vector3(0, Proportions.LengthOf(segment), 0), bones[segment.ToString()]);
            Assert.True(Vector3.Distance(end, bones[next.ToString()].Translation) < Tolerance, $"{segment} does not end at {next}.");
        }
    }

    [Theory]
    [InlineData(Male)]
    [InlineData(Female)]
    public void Skin_is_complete(string file)
    {
        var model = Load(file);
        for (var i = 0; i < model.Bones.Count; i++)
        {
            var bind = Matrix4x4.CreateFromQuaternion(model.Bones[i].Rotation) * Matrix4x4.CreateTranslation(model.Bones[i].Translation);
            var identity = model.InverseBindMatrices[i] * bind;
            Assert.True(Vector3.Distance(Vector3.Transform(Vector3.One, identity), Vector3.One) < Tolerance, model.Bones[i].Name);
        }

        foreach (var part in model.Meshes.Single())
        {
            Assert.Equal(part.Positions.Length, part.Normals.Length);
            Assert.Equal(part.Positions.Length * 4, part.Joints.Length);
            Assert.All(part.Weights, weight => Assert.Equal(1f, weight.X + weight.Y + weight.Z + weight.W, .001f));
            Assert.All(part.Joints, joint => Assert.True(joint < model.Bones.Count));
            Assert.All(part.Indices, index => Assert.True(index < part.Positions.Length));
        }
    }

    [Fact]
    public void Every_piece_of_equipment_has_a_model()
    {
        var models = Load(Equipment).Nodes.Select(node => node.Name).ToHashSet();
        foreach (var clip in content.Clips)
        {
            var placements = EquipmentRig.Place(clip, PoseSolver.Solve(clip.Keys[0], clip));
            Assert.All(placements, placement => Assert.Contains(placement.Model, models));
            Assert.Equal(clip.Props.Count + HeldModels(clip), placements.Count);
        }

        static int HeldModels(MotionClip clip) => clip.Held is null ? 0 : clip.Held.Kind == HeldKind.Dumbbells ? 2 : 1;
    }

    [Fact]
    public void Bars_run_through_both_hands()
    {
        foreach (var clip in content.Clips.Where(clip => clip.Held?.Kind is HeldKind.Barbell or HeldKind.CurlBar || clip.HasPullUpBar))
        {
            var pose = PoseSolver.Solve(ClipSampler.Sample(clip, .3f), clip);
            foreach (var hand in new[] { Segment.HandR, Segment.HandL })
            {
                Assert.True(MathF.Abs(Vector3.Dot(pose[hand].Front, Vector3.UnitZ)) > .9f, $"{clip.Id}: {hand} does not hold the bar.");
            }
        }
    }

    [Fact]
    public void Bones_stay_rigid_and_connected_in_every_exercise()
    {
        foreach (var clip in content.Clips)
        {
            for (var phase = 0f; phase < 1; phase += .1f)
            {
                var pose = PoseSolver.Solve(ClipSampler.Sample(clip, phase), clip);
                foreach (var (bone, world) in FigureRig.Place(clip, pose))
                {
                    Assert.True(MathF.Abs(world.GetDeterminant() - 1) < .001f, $"{clip.Id}: {bone} is distorted.");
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

    private static GlbFile Load(string file)
    {
        using var stream = typeof(FigureModelTests).Assembly.GetManifestResourceStream(file)!;
        return GlbFile.Load(stream);
    }
}
