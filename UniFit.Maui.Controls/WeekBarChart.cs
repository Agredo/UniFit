using CommunityToolkit.Maui;

namespace UniFit.Maui.Controls;

/// <summary>Workouts per week as bars, oldest week on the left. The current week is highlighted.</summary>
public partial class WeekBarChart : GraphicsView, IDrawable
{
    private const float Gap = 10;
    private const float LabelHeight = 20;
    private const float EmptyBarHeight = 4;

    public WeekBarChart()
    {
        Drawable = this;
        HeightRequest = 140;
    }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial IReadOnlyList<int>? Values { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? BarColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? HighlightColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? LabelColor { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Values is not { Count: > 0 } values)
        {
            return;
        }

        var width = (dirtyRect.Width - (Gap * (values.Count - 1))) / values.Count;
        var available = dirtyRect.Height - LabelHeight;
        var maximum = Math.Max(1, values.Max());

        canvas.FontSize = 12;
        canvas.FontColor = LabelColor ?? Colors.Gray;
        for (var i = 0; i < values.Count; i++)
        {
            var x = i * (width + Gap);
            var height = MathF.Max(EmptyBarHeight, available * values[i] / maximum);
            var y = dirtyRect.Height - height;
            canvas.FillColor = i == values.Count - 1 ? HighlightColor ?? Colors.White : BarColor ?? Colors.Gray;
            canvas.FillRoundedRectangle(x, y, width, height, MathF.Min(6, height / 2));
            if (values[i] > 0)
            {
                canvas.DrawString(values[i].ToString(), x, y - LabelHeight, width, LabelHeight, HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((WeekBarChart)bindable).Invalidate();
}
