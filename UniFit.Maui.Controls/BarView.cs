using CommunityToolkit.Maui;
using UniFit.Models.Equipment;

namespace UniFit.Maui.Controls;

/// <summary>A bar with its plates, to see at a glance what belongs on each side.</summary>
public partial class BarView : GraphicsView, IDrawable
{
    private const float GripWidth = 64;
    private const float PlateWidth = 11;
    private const float PlateGap = 2;
    private const float GroupGap = 7;
    private const float SleeveEnd = 9;
    private const float TextHeight = 18;
    private const float CharacterWidth = 6.6f;
    private const float FontSize = 12;
    private const double HeaviestPlate = 20;

    public BarView()
    {
        Drawable = this;
        HeightRequest = 84;
        InputTransparent = true;
    }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial BarPicture? Bar { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? PlateColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? MetalColor { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial Color? TextColor { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Bar is not { } bar || dirtyRect.Width <= 0)
        {
            return;
        }

        // Many plates on a small phone: everything gets smaller instead of being cut off.
        var half = (GripWidth / 2) + bar.Side.Sum(plates => WidthOf(plates) + GroupGap) + SleeveEnd;
        var scale = MathF.Min(1, dirtyRect.Width / (2 * half));
        canvas.Translate(dirtyRect.Center.X, dirtyRect.Top);
        canvas.Scale(scale, scale);

        var height = (dirtyRect.Height / scale) - TextHeight;
        var middle = height / 2;
        canvas.FillColor = MetalColor ?? Colors.Gray;
        canvas.FillRoundedRectangle(-half, middle - 3, 2 * half, 6, 3);
        canvas.FillRoundedRectangle(-GripWidth / 2, middle - 5, GripWidth, 10, 4);

        canvas.FontSize = FontSize;
        canvas.FontColor = TextColor ?? Colors.White;
        Write(canvas, bar.BarText, 0, GripWidth, height);

        var start = (GripWidth / 2) + GroupGap;
        foreach (var plates in bar.Side)
        {
            var width = WidthOf(plates);
            var center = start + (width / 2);
            foreach (var side in new[] { -1, 1 })
            {
                DrawPlates(canvas, plates, side * center, middle, height);
                Write(canvas, plates.Text, side * center, width, height);
            }

            start += width + GroupGap;
        }
    }

    private void DrawPlates(ICanvas canvas, BarPlates plates, float center, float middle, float height)
    {
        var size = height * (float)Math.Min(1, .3 + (.7 * Math.Sqrt(plates.Kilograms / HeaviestPlate)));
        canvas.FillColor = PlateColor ?? Colors.White;
        for (var i = 0; i < plates.Count; i++)
        {
            canvas.FillRoundedRectangle(center - (StackWidth(plates) / 2) + (i * (PlateWidth + PlateGap)), middle - (size / 2), PlateWidth, size, 3);
        }
    }

    private static void Write(ICanvas canvas, string text, float center, float width, float top) =>
        canvas.DrawString(text, center - (width / 2) - GroupGap, top, width + (2 * GroupGap), TextHeight, HorizontalAlignment.Center, VerticalAlignment.Center);

    private static float StackWidth(BarPlates plates) => (plates.Count * (PlateWidth + PlateGap)) - PlateGap;

    private static float WidthOf(BarPlates plates) => MathF.Max(StackWidth(plates), plates.Text.Length * CharacterWidth);

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((BarView)bindable).Invalidate();
}
