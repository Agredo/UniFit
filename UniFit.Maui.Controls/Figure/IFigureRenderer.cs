using UniFit.Models.Exercises;
using UniFit.Motion;

namespace UniFit.Maui.Controls.Figure;

/// <summary>Muscles to light up on the figure.</summary>
public sealed record MuscleHighlight(IReadOnlyList<Muscle> Primary, IReadOnlyList<Muscle> Secondary)
{
    public static MuscleHighlight None { get; } = new([], []);
}

/// <summary>
/// Everything a renderer needs for one frame. All geometry is 3D and in metres. A 2D renderer uses
/// <see cref="Bounds"/> to fit the projection, a 3D renderer can place its own camera instead.
/// </summary>
public sealed record FigureFrame(
    SkeletonPose Pose,
    Camera Camera,
    ViewBounds Bounds,
    MuscleHighlight Highlight,
    IReadOnlyList<MuscleShape> MuscleShapes,
    IReadOnlyList<MotionProp> Props,
    IReadOnlyList<WeightPart> Weights);

/// <summary>
/// Draws the training figure into a MAUI view. This is the only seam between the exercise motions and
/// a graphics engine: SkiaSharp today, an embedded 3D engine such as Stride later.
/// </summary>
public interface IFigureRenderer : IDisposable
{
    View View { get; }
    void Render(FigureFrame frame);
}

public interface IFigureRendererFactory
{
    IFigureRenderer Create();
}
