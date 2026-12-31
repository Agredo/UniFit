using System.Numerics;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using UniFit.Models.Exercises;
using UniFit.Motion;

namespace UniFit.Maui.Controls.Figure.Skia;

/// <param name="isGolden">Asked for every picture, so a change shows at once.</param>
public sealed class SkiaFigureRendererFactory(Func<bool> isGolden) : IFigureRendererFactory
{
    public bool Has3D => false;

    public IFigureRenderer Create(bool in3D) => new SkiaFigureRenderer(isGolden);
}

/// <summary>
/// Flat 2D look of the figure. Every body part is the convex hull of a few projected circles, and the
/// parts are painted from back to front. Muscles are clipped to the part they sit on.
/// </summary>
public sealed class SkiaFigureRenderer : IFigureRenderer
{
    private const int CirclePoints = 32;
    private const float OutlineWidth = .011f;
    private const float FarDepth = -.03f;
    private const float BenchHalfWidth = .14f;
    private const float BenchThickness = .05f;
    private const float BenchLegInset = .08f;
    private const float PullUpBarHalf = .6f;
    private const float RodWidth = .03f;

    private static readonly Palette Usual = Palette.Parse("#DCE7E0", "#8FA398", "#2F6B52", "#23483A", "#4DE790", "#2E9E62", "#4A3B33");
    private static readonly Palette Golden = Palette.Parse("#F2DC9A", "#B0934F", "#8A6A1F", "#5F4814", "#FFD75E", "#A8842B", "#6B4E16");
    private static readonly SKColor Outline = SKColor.Parse("#121A14");
    private static readonly SKColor Floor = SKColor.Parse("#2A382E");
    private static readonly SKColor Furniture = SKColor.Parse("#3A4A40");
    private static readonly SKColor Metal = SKColor.Parse("#9AA8A0");
    private static readonly SKColor Iron = SKColor.Parse("#5C6B62");
    private static readonly SKColor PrimaryMuscle = SKColor.Parse("#EBFF5A5F");
    private static readonly SKColor SecondaryMuscle = SKColor.Parse("#EBFFB04D");
    private static readonly SKColor OtherMuscle = SKColor.Parse("#30121A14");

    private readonly SKCanvasView canvasView = new();
    private readonly SKPaint fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeJoin = SKStrokeJoin.Round };
    private readonly TapGestureRecognizer tap = new();
    private readonly Func<bool> isGolden;
    private Action<Muscle>? muscleTapped;
    private FigureFrame? frame;

    public SkiaFigureRenderer(Func<bool> isGolden)
    {
        this.isGolden = isGolden;
        canvasView.PaintSurface += OnPaintSurface;
        tap.Tapped += OnTapped;
    }

    public View View => canvasView;

    public Action<Muscle>? MuscleTapped
    {
        get => muscleTapped;
        set
        {
            muscleTapped = value;
            canvasView.GestureRecognizers.Remove(tap);
            if (value is not null)
            {
                canvasView.GestureRecognizers.Add(tap);
            }
        }
    }

    public void Render(FigureFrame next)
    {
        frame = next;
        canvasView.InvalidateSurface();
    }

    public void Dispose()
    {
        MuscleTapped = null;
        canvasView.PaintSurface -= OnPaintSurface;
        fill.Dispose();
        stroke.Dispose();
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (frame is not { } current || e.GetPosition(canvasView) is not { } position || canvasView is not { Width: > 0, Height: > 0 })
        {
            return;
        }

        var view = new FlatView(current.Bounds, (float)canvasView.Width, (float)canvasView.Height);
        var point = view.FromPicture(new Vector2((float)position.X, (float)position.Y));
        if (MuscleRig.At(MuscleRig.Place(current.Pose, current.MuscleShapes), current.Camera, point) is { } muscle)
        {
            muscleTapped?.Invoke(muscle);
        }
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        if (frame is { } current && e.Info is { Width: > 0, Height: > 0 })
        {
            new Painter(this, canvas, current, e.Info).Paint();
        }
    }

    /// <summary>Arms and legs on the far side of the body are darker.</summary>
    private sealed record Palette(SKColor Skin, SKColor SkinFar, SKColor Pants, SKColor PantsFar, SKColor Shoe, SKColor ShoeFar, SKColor Hair)
    {
        public static Palette Parse(string skin, string skinFar, string pants, string pantsFar, string shoe, string shoeFar, string hair) =>
            new(SKColor.Parse(skin), SKColor.Parse(skinFar), SKColor.Parse(pants), SKColor.Parse(pantsFar), SKColor.Parse(shoe), SKColor.Parse(shoeFar), SKColor.Parse(hair));
    }

    private readonly record struct Circle(Vector3 Center, float Radius);

    private sealed record Layer(float Depth, Action Paint);

    /// <summary>Paints one frame. Holds the scale and offset so the drawing code stays readable.</summary>
    private sealed class Painter
    {
        private readonly SkiaFigureRenderer owner;
        private readonly SKCanvas canvas;
        private readonly FigureFrame frame;
        private readonly SkeletonPose pose;
        private readonly IReadOnlyList<PlacedMuscle> muscles;
        private readonly SKImageInfo info;
        private readonly FlatView view;
        private readonly Palette colors;
        private readonly float scale;
        private readonly float middleDepth;

        public Painter(SkiaFigureRenderer owner, SKCanvas canvas, FigureFrame frame, SKImageInfo info)
        {
            this.owner = owner;
            this.canvas = canvas;
            this.frame = frame;
            this.info = info;
            colors = owner.isGolden() ? Golden : Usual;
            pose = frame.Pose;
            muscles = [.. MuscleRig.Place(pose, frame.MuscleShapes).Where(muscle => muscle.IsVisibleTo(frame.Camera))];
            view = new FlatView(frame.Bounds, info.Width, info.Height);
            scale = view.Scale;
            middleDepth = (Depth(Joint.Chest) + Depth(Joint.Pelvis)) / 2;
        }

        public void Paint()
        {
            PaintScene();

            var layers = new List<Layer> { new(middleDepth, PaintTrunk) };
            AddArm(layers, Joint.ShoulderR, Joint.ElbowR, Joint.WristR, Joint.HandTipR, Segment.UpperArmR, Segment.ForearmR);
            AddArm(layers, Joint.ShoulderL, Joint.ElbowL, Joint.WristL, Joint.HandTipL, Segment.UpperArmL, Segment.ForearmL);
            AddLeg(layers, Joint.HipR, Joint.KneeR, Joint.AnkleR, Joint.ToeR, Segment.ThighR, Segment.ShinR);
            AddLeg(layers, Joint.HipL, Joint.KneeL, Joint.AnkleL, Joint.ToeL, Segment.ThighL, Segment.ShinL);

            // Weights lie either in front of the body or behind it, never in between.
            var weights = frame.Weights.OrderBy(part => Depth(part.Center)).ToList();
            foreach (var part in weights.Where(part => !IsInFront(part)))
            {
                PaintWeight(part);
            }

            foreach (var layer in layers.OrderBy(layer => layer.Depth))
            {
                layer.Paint();
            }

            foreach (var part in weights.Where(IsInFront))
            {
                PaintWeight(part);
            }
        }

        private void PaintScene()
        {
            owner.stroke.Color = Floor;
            owner.stroke.StrokeWidth = MathF.Max(2, scale * .012f);
            var floorY = view.ToPicture(new Vector3(0, -.02f, 0)).Y;
            canvas.DrawLine(0, floorY, info.Width, floorY, owner.stroke);

            foreach (var wall in frame.Props.Where(prop => prop.Type == "wall"))
            {
                var x = ToScreen(frame.Camera.Project(new Vector3(wall.X, 0, 0))).X;
                canvas.DrawLine(x, 0, x, floorY, owner.stroke);
            }

            foreach (var bar in frame.Props.Where(prop => prop.Type == "bar"))
            {
                PaintRod(new Vector3(bar.X, bar.Y, -PullUpBarHalf), new Vector3(bar.X, bar.Y, PullUpBarHalf), Metal);
            }

            foreach (var bench in frame.Props.Where(prop => prop.Type == "bench"))
            {
                PaintBench(bench);
            }
        }

        private void PaintBench(MotionProp bench)
        {
            foreach (var x in new[] { bench.X + BenchLegInset, bench.X + bench.Length - BenchLegInset })
            {
                foreach (var z in new[] { -.1f, .1f })
                {
                    PaintRod(new Vector3(x, 0, z), new Vector3(x, bench.Y, z), Furniture);
                }
            }

            var corners =
                from x in new[] { bench.X, bench.X + bench.Length }
                from y in new[] { bench.Y - BenchThickness, bench.Y }
                from z in new[] { -BenchHalfWidth, BenchHalfWidth }
                select new Circle(frame.Camera.Project(new Vector3(x, y, z)), .012f);
            using var seat = HullOf(corners.ToArray());
            Fill(seat, Furniture);
        }

        private void PaintRod(Vector3 from, Vector3 to, SKColor color)
        {
            owner.stroke.Color = color;
            owner.stroke.StrokeWidth = RodWidth * scale;
            canvas.DrawLine(ToScreen(frame.Camera.Project(from)), ToScreen(frame.Camera.Project(to)), owner.stroke);
        }

        private bool IsInFront(WeightPart part) => Depth(part.Center) > middleDepth - .02f;

        private void PaintWeight(WeightPart part)
        {
            Circle[] circles = part.Kind == WeightPartKind.Disc
                ? RimOf(part)
                : [new Circle(frame.Camera.Project(part.Start), part.Radius), new Circle(frame.Camera.Project(part.End), part.Radius)];
            using var path = HullOf(circles);
            Fill(path, part.Kind == WeightPartKind.Rod ? Metal : Iron);
            Stroke(path);
        }

        private Circle[] RimOf(WeightPart disc)
        {
            const int Points = 20;
            var axis = Vector3.Normalize(disc.End - disc.Start);
            var first = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
            var second = Vector3.Cross(axis, first);
            var rim = new Circle[Points * 2];
            for (var i = 0; i < Points; i++)
            {
                var (sin, cos) = MathF.SinCos(i * 2 * MathF.PI / Points);
                var offset = ((first * cos) + (second * sin)) * disc.Radius;
                rim[i] = new Circle(frame.Camera.Project(disc.Start + offset), .004f);
                rim[Points + i] = new Circle(frame.Camera.Project(disc.End + offset), .004f);
            }

            return rim;
        }

        private void AddArm(List<Layer> layers, Joint shoulder, Joint elbow, Joint wrist, Joint tip, Segment upper, Segment fore)
        {
            var depth = (Depth(shoulder) + Depth(elbow) + Depth(wrist)) / 3;
            var isFar = depth - middleDepth < FarDepth;
            var skin = isFar ? colors.SkinFar : colors.Skin;
            layers.Add(new Layer(depth + (isFar ? 0 : .1f), () =>
            {
                PaintPart(skin, upper, At(shoulder, .058f), At(elbow, .043f));
                PaintPart(skin, fore, At(elbow, .043f), At(wrist, .030f));
                PaintPart(skin, null, At(wrist, .033f), At(tip, .022f));
            }));
        }

        private void AddLeg(List<Layer> layers, Joint hip, Joint knee, Joint ankle, Joint toe, Segment thigh, Segment shin)
        {
            var depth = (Depth(hip) + Depth(knee) + Depth(ankle)) / 3;
            var isFar = Depth(hip) - Depth(Joint.Pelvis) < FarDepth;
            layers.Add(new Layer(depth + (isFar ? -.1f : .05f), () =>
            {
                PaintPart(isFar ? colors.ShoeFar : colors.Shoe, null, At(ankle, .042f), At(toe, .026f));
                PaintPart(isFar ? colors.SkinFar : colors.Skin, shin, At(knee, .056f), At(ankle, .036f));
                PaintPart(isFar ? colors.PantsFar : colors.Pants, thigh, At(hip, .088f), At(knee, .056f));
            }));
        }

        private void PaintTrunk()
        {
            PaintPart(colors.Skin, null, At(Joint.Chest, .045f), At(Joint.Head, .05f));
            PaintPart(colors.Pants, Segment.Lumbar, At(Joint.Waist, .092f), At(Joint.HipR, .09f), At(Joint.HipL, .09f));
            PaintPart(colors.Skin, Segment.Thorax, At(Joint.Chest, .105f), At(Joint.ShoulderR, .062f), At(Joint.ShoulderL, .062f), At(Joint.Waist, .092f));
            PaintHead();
        }

        private void PaintHead()
        {
            var (up, front) = pose[Segment.Head];
            var center = ToScreen(frame.Camera.Project(pose[Joint.Head]));
            var hair = ToScreen(frame.Camera.Project(pose[Joint.Head] + (up * .045f) - (front * .05f)));

            using var head = new SKPath();
            head.AddCircle(center.X, center.Y, .105f * scale);
            Fill(head, colors.Skin);
            canvas.Save();
            canvas.ClipPath(head, antialias: true);
            owner.fill.Color = colors.Hair;
            canvas.DrawCircle(hair, .095f * scale, owner.fill);
            canvas.Restore();
            Stroke(head);
        }

        private void PaintPart(SKColor color, Segment? segment, params Circle[] circles)
        {
            using var outline = HullOf(circles);
            Fill(outline, color);
            if (segment is { } value)
            {
                canvas.Save();
                canvas.ClipPath(outline, antialias: true);
                if (frame.Highlight.ShowsOthers)
                {
                    PaintMuscles(value, _ => true, OtherMuscle);
                }

                PaintMuscles(value, frame.Highlight.Secondary.Contains, SecondaryMuscle);
                PaintMuscles(value, frame.Highlight.Primary.Contains, PrimaryMuscle);
                canvas.Restore();
            }

            Stroke(outline);
        }

        private void PaintMuscles(Segment segment, Func<Muscle, bool> isWanted, SKColor color)
        {
            foreach (var muscle in muscles.Where(muscle => muscle.Segment == segment && isWanted(muscle.Muscle)))
            {
                using var path = HullOf([
                    new Circle(frame.Camera.Project(muscle.Start), muscle.Radius),
                    new Circle(frame.Camera.Project(muscle.End), muscle.Radius)]);
                Fill(path, color);
            }
        }

        private float Depth(Joint joint) => Depth(pose[joint]);

        private float Depth(Vector3 point) => frame.Camera.Project(point).Z;

        private Circle At(Joint joint, float radius) => new(frame.Camera.Project(pose[joint]), radius);

        private SKPoint ToScreen(Vector3 projected)
        {
            var point = view.ToPicture(projected);
            return new SKPoint(point.X, point.Y);
        }

        private void Fill(SKPath path, SKColor color)
        {
            owner.fill.Color = color;
            canvas.DrawPath(path, owner.fill);
        }

        private void Stroke(SKPath path)
        {
            owner.stroke.Color = Outline;
            owner.stroke.StrokeWidth = MathF.Max(1, scale * OutlineWidth);
            canvas.DrawPath(path, owner.stroke);
        }

        /// <summary>Convex hull around all circles (monotone chain).</summary>
        private SKPath HullOf(ReadOnlySpan<Circle> circles)
        {
            var points = new List<SKPoint>(circles.Length * CirclePoints);
            foreach (var circle in circles)
            {
                var center = ToScreen(circle.Center);
                for (var i = 0; i < CirclePoints; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * 2 * MathF.PI / CirclePoints);
                    points.Add(new SKPoint(center.X + (circle.Radius * scale * cos), center.Y + (circle.Radius * scale * sin)));
                }
            }

            points.Sort(static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));

            var hull = new List<SKPoint>(points.Count);
            AddHalf(points, hull);
            points.Reverse();
            AddHalf(points, hull);

            var path = new SKPath();
            path.AddPoly(hull.ToArray(), close: true);
            return path;
        }

        private static void AddHalf(List<SKPoint> points, List<SKPoint> hull)
        {
            var first = hull.Count;
            foreach (var point in points)
            {
                while (hull.Count - first >= 2 && Cross(hull[^2], hull[^1], point) <= 0)
                {
                    hull.RemoveAt(hull.Count - 1);
                }

                hull.Add(point);
            }

            hull.RemoveAt(hull.Count - 1);
        }

        private static float Cross(SKPoint a, SKPoint b, SKPoint c) =>
            ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
    }
}
