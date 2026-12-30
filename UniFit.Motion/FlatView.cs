using System.Numerics;

namespace UniFit.Motion;

/// <summary>Fits the projected figure into a picture and stands it on the lower edge of what it needs.</summary>
public readonly struct FlatView
{
    private readonly float originX;
    private readonly float originY;

    public FlatView(ViewBounds bounds, float width, float height)
    {
        var needsHeight = bounds.MaxY - bounds.MinY;
        Scale = MathF.Min(width / (bounds.MaxX - bounds.MinX), height / needsHeight);
        originX = (width / 2) - ((bounds.MinX + bounds.MaxX) / 2 * Scale);
        originY = height - ((height - (needsHeight * Scale)) / 2) + (bounds.MinY * Scale);
    }

    /// <summary>Size of a metre in the picture.</summary>
    public float Scale { get; }

    public Vector2 ToPicture(Vector3 projected) => new(originX + (projected.X * Scale), originY - (projected.Y * Scale));

    /// <summary>Metres on the picture, as in <see cref="Camera.Project"/>.</summary>
    public Vector2 FromPicture(Vector2 point) => new((point.X - originX) / Scale, (originY - point.Y) / Scale);
}
