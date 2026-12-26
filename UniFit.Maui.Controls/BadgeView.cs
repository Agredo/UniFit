using CommunityToolkit.Maui;

namespace UniFit.Maui.Controls;

/// <summary>A star inside a ring that fills up towards the next tier.</summary>
public partial class BadgeView : GraphicsView, IDrawable
{
    private const float RingWidth = 5;
    private const int StarPoints = 5;
    private const float InnerStarShare = .45f;

    public BadgeView()
    {
        Drawable = this;
        HeightRequest = 72;
        WidthRequest = 72;
    }

    /// <summary>0 to 1.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial double Progress { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial bool IsEarned { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? EarnedColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? TrackColor { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var earned = EarnedColor ?? Colors.White;
        var track = TrackColor ?? Colors.Gray;
        var center = dirtyRect.Center;
        var radius = (MathF.Min(dirtyRect.Width, dirtyRect.Height) - RingWidth) / 2;

        canvas.StrokeSize = RingWidth;
        canvas.StrokeColor = track;
        canvas.DrawCircle(center, radius);

        // The ring is a line of short pieces: arcs behave differently per platform when they are full.
        canvas.StrokeColor = earned;
        canvas.StrokeLineCap = LineCap.Round;
        var steps = (int)(Math.Clamp(Progress, 0, 1) * 72);
        if (steps > 0)
        {
            var ring = new PathF(PointAt(center, radius, 0));
            for (var i = 1; i <= steps; i++)
            {
                ring.LineTo(PointAt(center, radius, i / 72f));
            }

            canvas.DrawPath(ring);
        }

        var star = new PathF();
        for (var i = 0; i < StarPoints * 2; i++)
        {
            var point = PointAt(center, radius * .62f * (i % 2 == 0 ? 1 : InnerStarShare), i / (StarPoints * 2f));
            if (i == 0)
            {
                star.MoveTo(point);
            }
            else
            {
                star.LineTo(point);
            }
        }

        star.Close();
        canvas.FillColor = IsEarned ? earned : track;
        canvas.FillPath(star);
    }

    /// <param name="turn">0 is the top, 1 a full turn clockwise.</param>
    private static PointF PointAt(PointF center, float radius, float turn)
    {
        var angle = turn * MathF.Tau;
        return new PointF(center.X + (radius * MathF.Sin(angle)), center.Y - (radius * MathF.Cos(angle)));
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((BadgeView)bindable).Invalidate();
}
