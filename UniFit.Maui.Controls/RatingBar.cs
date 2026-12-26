using CommunityToolkit.Maui;

namespace UniFit.Maui.Controls;

/// <summary>Five dots, filled up to <see cref="Value"/>.</summary>
public partial class RatingBar : GraphicsView, IDrawable
{
    private const int Count = 5;

    public RatingBar()
    {
        Drawable = this;
        HeightRequest = 14;
        WidthRequest = 100;
    }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial int Value { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? FillColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? TrackColor { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var size = MathF.Min(dirtyRect.Height, dirtyRect.Width / (Count * 1.5f));
        for (var i = 0; i < Count; i++)
        {
            canvas.FillColor = i < Value ? FillColor ?? Colors.White : TrackColor ?? Colors.Gray;
            canvas.FillEllipse(i * size * 1.5f, (dirtyRect.Height - size) / 2, size, size);
        }
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((RatingBar)bindable).Invalidate();
}
