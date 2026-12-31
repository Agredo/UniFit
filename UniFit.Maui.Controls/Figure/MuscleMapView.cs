using System.Windows.Input;
using CommunityToolkit.Maui;
using UniFit.Models.Exercises;

namespace UniFit.Maui.Controls.Figure;

/// <summary>
/// The whole body with the trained muscles in colour: the front and the back side by side, or one 3D figure to turn.
/// It only exists while it is visible, because a 3D engine takes its time.
/// </summary>
public partial class MuscleMapView : ContentView
{
    private const string StandingClip = "mountain-pose";
    private const double Front = 90;
    private const double Back = -90;

    private readonly List<ExerciseFigureView> figures = [];
    private Grid? body;

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial IReadOnlyList<Muscle>? PrimaryMuscles { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial IReadOnlyList<Muscle>? SecondaryMuscles { get; set; }

    /// <summary>Gets the <see cref="Muscle"/> that was tapped.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnChanged))]
    public partial ICommand? MuscleTappedCommand { get; set; }

    /// <summary>Shows the 3D figure, if the app has one. Set it before the view is shown.</summary>
    [BindableProperty]
    public partial bool Prefers3D { get; set; }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        UpdateContent();
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsVisible))
        {
            UpdateContent();
        }
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((MuscleMapView)bindable).UpdateFigures();

    private void UpdateContent()
    {
        if (Handler?.MauiContext?.Services is not { } services)
        {
            return;
        }

        if (IsVisible && body is null)
        {
            body = CreateBody(Prefers3D && services.GetRequiredService<IFigureRendererFactory>().Has3D);
            UpdateFigures();
        }

        Content = IsVisible ? body : null;
    }

    private Grid CreateBody(bool in3D)
    {
        var grid = new Grid();
        foreach (var yaw in in3D ? [Front] : new[] { Front, Back })
        {
            var figure = new ExerciseFigureView { ClipId = StandingClip, IsStill = true, Yaw = yaw, Prefers3D = in3D };
            figures.Add(figure);
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.Add(figure, grid.ColumnDefinitions.Count - 1);
        }

        return grid;
    }

    private void UpdateFigures()
    {
        foreach (var figure in figures)
        {
            figure.PrimaryMuscles = PrimaryMuscles;
            figure.SecondaryMuscles = SecondaryMuscles;
            figure.MuscleTappedCommand = MuscleTappedCommand;
        }
    }
}
