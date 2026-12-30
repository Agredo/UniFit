using System.Windows.Input;
using CommunityToolkit.Maui;
using UniFit.Models.Exercises;
using UniFit.Motion;

namespace UniFit.Maui.Controls.Figure;

/// <summary>
/// Shows an exercise as a looping animation. Knows time and data only; the drawing is left to the
/// <see cref="IFigureRenderer"/> registered in the service collection.
/// </summary>
public partial class ExerciseFigureView : ContentView
{
    private const double FrameMilliseconds = 1000d / 30;
    private const float StillPhase = .5f;

    private IDispatcherTimer? timer;
    private IFigureRenderer? renderer;
    private IMotionCatalog? catalog;
    private MotionClip? clip;
    private Camera camera;
    private ViewBounds bounds;
    private long startedAt;

    public ExerciseFigureView()
    {
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
        InputTransparent = true;
    }

    /// <summary>Id of the motion clip; the same as the exercise id.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnClipChanged))]
    public partial string? ClipId { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnAppearanceChanged))]
    public partial IReadOnlyList<Muscle>? PrimaryMuscles { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnAppearanceChanged))]
    public partial IReadOnlyList<Muscle>? SecondaryMuscles { get; set; }

    /// <summary>Shows one typical pose instead of the loop. Used in lists.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnStillChanged))]
    public partial bool IsStill { get; set; }

    /// <summary>Camera angle in degrees; null keeps the angle of the clip.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnClipChanged))]
    public partial double? Yaw { get; set; }

    /// <summary>Allows a 3D figure here, if the app has one. Set it before the view is shown.</summary>
    [BindableProperty]
    public partial bool Prefers3D { get; set; }

    /// <summary>Gets the <see cref="Muscle"/> that was tapped. Without it, a flat figure lets touches through.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnMuscleTappedCommandChanged))]
    public partial ICommand? MuscleTappedCommand { get; set; }

    private static void OnMuscleTappedCommandChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ExerciseFigureView)bindable;
        view.UpdateTouch();
        view.Draw();
    }

    private static void OnClipChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ExerciseFigureView)bindable).LoadClip();

    private static void OnAppearanceChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ExerciseFigureView)bindable).Draw();

    private static void OnStillChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ExerciseFigureView)bindable).UpdateTimer();

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (renderer is not null || Handler?.MauiContext?.Services is not { } services)
        {
            return;
        }

        catalog = services.GetRequiredService<IMotionCatalog>();
        renderer = services.GetRequiredService<IFigureRendererFactory>().Create(Prefers3D);
        UpdateTouch();
        Content = renderer.View;
        LoadClip();
    }

    private void UpdateTouch()
    {
        if (renderer is not null)
        {
            renderer.MuscleTapped = MuscleTappedCommand is { } command ? muscle => command.Execute(muscle) : null;
            InputTransparent = !renderer.IsInteractive && MuscleTappedCommand is null;
        }
    }

    private void LoadClip()
    {
        if (catalog is null)
        {
            return;
        }

        clip = catalog.Find(ClipId);
        if (clip is not null)
        {
            camera = new Camera((float)(Yaw ?? clip.Yaw), clip.Pitch);
            bounds = ViewBounds.Of(clip, camera);
            startedAt = Environment.TickCount64;
        }

        Draw();
    }

    private void Start()
    {
        if (timer is null)
        {
            timer = Dispatcher.CreateTimer();
            timer.Interval = TimeSpan.FromMilliseconds(FrameMilliseconds);
            timer.Tick += (_, _) => Draw();
        }

        UpdateTimer();
        Draw();
    }

    private void Stop() => timer?.Stop();

    private void UpdateTimer()
    {
        if (IsStill || !IsLoaded)
        {
            timer?.Stop();
        }
        else
        {
            timer?.Start();
        }

        Draw();
    }

    private void Draw()
    {
        if (renderer is null || catalog is null || clip is null)
        {
            return;
        }

        var phase = IsStill ? StillPhase : (Environment.TickCount64 - startedAt) / 1000f / clip.Duration;
        var pose = PoseSolver.Solve(ClipSampler.Sample(clip, phase), clip);
        renderer.Render(new FigureFrame(
            clip,
            pose,
            camera,
            bounds,
            new MuscleHighlight(PrimaryMuscles ?? [], SecondaryMuscles ?? [], MuscleTappedCommand is not null),
            catalog.MuscleShapes,
            clip.Props,
            WeightRig.Place(clip, pose)));
    }
}
