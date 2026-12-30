using System.Numerics;
using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Motion;
using Xunit;

namespace UniFit.Tests;

/// <summary>A tap on the figure has to find the muscle that is drawn there.</summary>
public class MusclePickTests
{
    private const int SamplesPerMuscle = 12;

    private readonly ContentCatalog content = new();

    [Fact]
    public void Every_muscle_can_be_tapped_on_the_flat_figure()
    {
        // The front and the back, as MuscleMapView shows them. Counts how many square centimetres lead to each muscle.
        var clip = content.Find("mountain-pose")!;
        var pose = PoseSolver.Solve(ClipSampler.Sample(clip, .5f), clip);
        var muscles = MuscleRig.Place(pose, content.MuscleShapes);
        var area = new Dictionary<Muscle, int>();
        foreach (var yaw in new[] { 90f, -90f })
        {
            var camera = new Camera(yaw, clip.Pitch);
            var bounds = ViewBounds.Of(clip, camera);
            for (var x = bounds.MinX; x < bounds.MaxX; x += .01f)
            {
                for (var y = bounds.MinY; y < bounds.MaxY; y += .01f)
                {
                    if (MuscleRig.At(muscles, camera, new Vector2(x, y)) is { } muscle)
                    {
                        area[muscle] = area.GetValueOrDefault(muscle) + 1;
                    }
                }
            }

            Assert.Null(MuscleRig.At(muscles, camera, new Vector2(bounds.MinX, bounds.MaxY)));
        }

        Assert.All(Enum.GetValues<Muscle>(), muscle => Assert.True(area.GetValueOrDefault(muscle) >= 20, $"{muscle}: {area.GetValueOrDefault(muscle)} cm²"));
    }

    [Fact]
    public void The_chest_is_in_front_and_the_glutes_are_behind()
    {
        var clip = content.Find("mountain-pose")!;
        var pose = PoseSolver.Solve(ClipSampler.Sample(clip, .5f), clip);
        var muscles = MuscleRig.Place(pose, content.MuscleShapes);
        Assert.True(IsVisible(Muscle.Chest, 90) && !IsVisible(Muscle.Chest, -90));
        Assert.True(IsVisible(Muscle.Glutes, -90) && !IsVisible(Muscle.Glutes, 90));

        bool IsVisible(Muscle muscle, float yaw) => muscles.Where(placed => placed.Muscle == muscle).All(placed => placed.IsVisibleTo(new Camera(yaw, 0)));
    }

    [Fact]
    public void A_point_on_the_picture_leads_back_to_where_it_came_from()
    {
        var view = new FlatView(new ViewBounds(-.5f, .7f, -.1f, 1.9f), 300, 400);
        var point = view.FromPicture(view.ToPicture(new Vector3(.2f, 1.1f, 0)));
        Assert.True(Vector2.Distance(point, new Vector2(.2f, 1.1f)) < .001f);
    }

    [Theory]
    [InlineData("unifit-figure-male.glb")]
    [InlineData("unifit-figure-female.glb")]
    public void Every_muscle_can_be_tapped_on_the_3D_figure(string file)
    {
        var model = Load(file);
        var picker = new FigurePicker(model);
        var bind = model.Bones.Select(bone => (bone.Name, Matrix4x4.CreateFromQuaternion(bone.Rotation) * Matrix4x4.CreateTranslation(bone.Translation))).ToList();
        foreach (var part in model.Meshes[0])
        {
            if (!Enum.TryParse<Muscle>(model.Materials[part.Material].Name, out var muscle))
            {
                continue;
            }

            // From just above the skin straight down. Along the borders the neighbour may win.
            var samples = Enumerable.Range(0, part.Positions.Length).Where(i => i % (part.Positions.Length / SamplesPerMuscle) == 0).ToList();
            var hits = samples.Count(i => picker.At(part.Positions[i] + (part.Normals[i] * .05f), -part.Normals[i], bind) == muscle);
            Assert.True(hits * 2 >= samples.Count, $"{muscle}: {hits} of {samples.Count}");
        }

        Assert.Null(picker.At(new Vector3(5, 3, 0), -Vector3.UnitX, bind));
    }

    [Theory]
    [InlineData("unifit-figure-male.glb")]
    [InlineData("unifit-figure-female.glb")]
    public void The_3D_figure_is_hit_where_it_stands(string file)
    {
        // The flat figure and the 3D figure share the skeleton, so the middle of a large muscle is the same place.
        var clip = content.Find("mountain-pose")!;
        var pose = PoseSolver.Solve(ClipSampler.Sample(clip, .5f), clip);
        var picker = new FigurePicker(Load(file));
        var bones = FigureRig.Place(clip, pose).ToList();
        foreach (var (muscle, look) in new[] { (Muscle.Chest, -1), (Muscle.Abs, -1), (Muscle.Quads, -1), (Muscle.Glutes, 1), (Muscle.Hamstrings, 1), (Muscle.Calves, 1) })
        {
            var placed = MuscleRig.Place(pose, content.MuscleShapes).First(placed => placed.Muscle == muscle);
            var middle = (placed.Start + placed.End) / 2;
            Assert.Equal(muscle, picker.At(middle - (Vector3.UnitX * look * 3), Vector3.UnitX * look, bones));
        }
    }

    [Fact]
    public void Every_muscle_belongs_to_one_region()
    {
        var muscles = Enum.GetValues<BodyRegion>().SelectMany(region => region.Muscles()).ToList();
        Assert.Equal(Enum.GetValues<Muscle>(), muscles.Order());
    }

    private static GlbFile Load(string file)
    {
        using var stream = typeof(MusclePickTests).Assembly.GetManifestResourceStream(file)!;
        return GlbFile.Load(stream);
    }
}
