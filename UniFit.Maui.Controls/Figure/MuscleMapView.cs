using CommunityToolkit.Maui;
using UniFit.Models.Exercises;

namespace UniFit.Maui.Controls.Figure;

/// <summary>
/// The figure from the front and from the back with the trained muscles in colour. Uses the same
/// renderer as the animation, so a 3D renderer changes both at once.
/// </summary>
public partial class MuscleMapView : ContentView
{
    private const string StandingClip = "mountain-pose";

    private readonly ExerciseFigureView front = new() { ClipId = StandingClip, IsStill = true, Yaw = 90 };
    private readonly ExerciseFigureView back = new() { ClipId = StandingClip, IsStill = true, Yaw = -90 };

    public MuscleMapView()
    {
        var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)] };
        grid.Add(front, 0);
        grid.Add(back, 1);
        Content = grid;
    }

    [BindableProperty(PropertyChangedMethodName = nameof(OnMusclesChanged))]
    public partial IReadOnlyList<Muscle>? PrimaryMuscles { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnMusclesChanged))]
    public partial IReadOnlyList<Muscle>? SecondaryMuscles { get; set; }

    private static void OnMusclesChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var map = (MuscleMapView)bindable;
        foreach (var figure in new[] { map.front, map.back })
        {
            figure.PrimaryMuscles = map.PrimaryMuscles;
            figure.SecondaryMuscles = map.SecondaryMuscles;
        }
    }
}
