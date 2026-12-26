using CommunityToolkit.Maui;

namespace UniFit.Maui.Controls;

/// <summary>Values over time as a line, oldest on the left. The latest value is labelled.</summary>
public partial class LineChart : GraphicsView, IDrawable
{
    private const float SidePadding = 8;
    private const float LabelWidth = 48;
    private const float LabelHeight = 18;
    private const float PointRadius = 3;

    public LineChart()
    {
        Drawable = this;
        HeightRequest = 120;
    }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial IReadOnlyList<double>? Values { get; set; }

    /// <summary>Drawn as a dashed line. 0 means none.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial double Target { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? LineColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? LabelColor { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Values is not { Count: > 0 } values)
        {
            return;
        }

        var highest = Math.Max(values.Max(), Target);
        var lowest = values.Min();
        var range = highest - lowest;
        if (range <= 0)
        {
            range = 1; // All values are equal: a flat line at the bottom.
        }

        var top = LabelHeight;
        var bottom = dirtyRect.Height - SidePadding;
        var right = dirtyRect.Width - LabelWidth;
        float X(int index) => values.Count == 1 ? SidePadding : SidePadding + ((right - SidePadding) * index / (values.Count - 1));
        float Y(double value) => bottom - ((bottom - top) * (float)((value - lowest) / range));

        canvas.FontSize = 12;
        canvas.FontColor = LabelColor ?? Colors.Gray;
        if (Target > 0)
        {
            canvas.StrokeColor = LabelColor ?? Colors.Gray;
            canvas.StrokeSize = 1;
            canvas.StrokeDashPattern = [4, 4];
            canvas.DrawLine(SidePadding, Y(Target), right, Y(Target));
            canvas.StrokeDashPattern = null;
            Label(canvas, Target, right, Y(Target));
        }

        var line = new PathF(X(0), Y(values[0]));
        for (var i = 1; i < values.Count; i++)
        {
            line.LineTo(X(i), Y(values[i]));
        }

        canvas.StrokeColor = LineColor ?? Colors.White;
        canvas.FillColor = canvas.StrokeColor = LineColor ?? Colors.White;
        canvas.StrokeSize = 2.5f;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(line);
        for (var i = 0; i < values.Count; i++)
        {
            canvas.FillCircle(X(i), Y(values[i]), PointRadius);
        }

        if (Target <= 0 || Math.Abs(Y(values[^1]) - Y(Target)) > LabelHeight)
        {
            Label(canvas, values[^1], right, Y(values[^1]));
        }
    }

    private static void Label(ICanvas canvas, double value, float x, float y) =>
        canvas.DrawString(value.ToString("0.#"), x + 6, y - (LabelHeight / 2), LabelWidth - 6, LabelHeight, HorizontalAlignment.Left, VerticalAlignment.Center);

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((LineChart)bindable).Invalidate();
}
