using UniFit.Models.Exercises;
using UniFit.Motion;

namespace UniFit.Maui.Controls.Figure;

/// <summary>Muscles to light up on the figure.</summary>
/// <param name="ShowsOthers">Hints at the other muscles, so that there is something to tap. The 3D figure always shows them.</param>
public sealed record MuscleHighlight(IReadOnlyList<Muscle> Primary, IReadOnlyList<Muscle> Secondary, bool ShowsOthers = false)
{
    public static MuscleHighlight None { get; } = new([], []);
}

/// <summary>
/// Everything a renderer needs for one frame. All geometry is 3D and in metres. A 2D renderer uses
/// <see cref="Bounds"/> to fit the projection, a 3D renderer can place its own camera instead.
/// </summary>
public sealed record FigureFrame(
    MotionClip Clip,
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

    /// <summary>True when the view reacts to touch or the mouse, for example to turn the figure.</summary>
    bool IsInteractive => false;

    /// <summary>Called on the UI thread with a muscle the user has tapped. Null switches tapping off.</summary>
    Action<Muscle>? MuscleTapped { get; set; }

    void Render(FigureFrame frame);
}

public interface IFigureRendererFactory
{
    /// <summary>Whether <see cref="Create"/> gives a 3D figure when it is asked for one.</summary>
    bool Has3D { get; }

    /// <param name="in3D">
    /// The view is large and stands alone on its page, so a 3D engine may run in it. Small figures in lists stay flat.
    /// </param>
    IFigureRenderer Create(bool in3D);
}
