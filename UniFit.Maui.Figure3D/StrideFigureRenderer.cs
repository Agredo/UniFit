using Microsoft.Extensions.Logging;
using Stride.Maui;
using UniFit.Maui.Controls.Figure;
using UniFit.Maui.Controls.Figure.Skia;
using UniFit.Models.Exercises;
using UniFit.Services.Settings;
using UniFit.Services.Support;

namespace UniFit.Maui.Figure3D;

public sealed class StrideFigureRendererFactory(IAppSettings settings, ISupporterService supporter, ILogger<StrideFigureRenderer> logger) : IFigureRendererFactory
{
    public bool Has3D => settings.Figure != FigureStyle.Flat;

    public IFigureRenderer Create(bool in3D) =>
        in3D && Has3D
            ? new StrideFigureRenderer(settings.Figure, () => supporter.HasGoldenFigure, logger)
            : new SkiaFigureRenderer(() => supporter.HasGoldenFigure);
}

/// <summary>
/// Shows the figure in a Stride view. The engine only runs while the view is on screen. If it fails, the
/// 2D figure takes over and the reason stands below it.
/// </summary>
public sealed class StrideFigureRenderer : IFigureRenderer
{
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(150);

    // How often to look whether the engine of another page has ended.
    private const int MaximumWaits = 20;

    // The newest view of all pages. A page that is covered by another one ends its engine a little later.
    private static StrideView? newest;

    private readonly FigureStyle style;
    private readonly Func<bool> isGolden;
    private readonly ILogger logger;
    private readonly ActivityIndicator progress = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
    private readonly Grid root = [];
    private readonly IDispatcherTimer timer;
    private StrideView? view;
    private StrideView? closing;
    private SkiaFigureRenderer? fallback;
    private FigureGame? game;
    private FigureFrame? frame;
    private int waits;
    private Action<Muscle>? muscleTapped;

    public StrideFigureRenderer(FigureStyle style, Func<bool> isGolden, ILogger logger)
    {
        this.style = style;
        this.isGolden = isGolden;
        this.logger = logger;
        EngineLog.Attach(logger);
        EngineLog.ShaderFailed += OnShaderFailed;
        timer = root.Dispatcher.CreateTimer();
        timer.Interval = Settle;
        timer.Tick += OnTimer;
        root.Loaded += OnPlaceChanged;
        root.Unloaded += OnPlaceChanged;
        root.Add(progress);
    }

    public View View => root;

    public bool IsInteractive => true;

    public Action<Muscle>? MuscleTapped
    {
        get => muscleTapped;
        set
        {
            muscleTapped = value;
            if (fallback is not null)
            {
                fallback.MuscleTapped = value;
            }
        }
    }

    public void Render(FigureFrame next)
    {
        frame = next;
        game?.Show(next);
        fallback?.Render(next);
    }

    public void Dispose()
    {
        EngineLog.ShaderFailed -= OnShaderFailed;
        root.Loaded -= OnPlaceChanged;
        root.Unloaded -= OnPlaceChanged;
        timer.Stop();
        Close();
        fallback?.Dispose();
    }

    // A page that opens, or a tour that starts on it, takes the view out of the window and puts it back. Windows
    // may report that in the wrong order: loaded, then unloaded. The Stride view then waits forever to be
    // loaded. So every change gets a new view, once the page has settled.
    private void OnPlaceChanged(object? sender, EventArgs e)
    {
        Close();
        if (fallback is null)
        {
            progress.IsRunning = true;
            waits = 0;
            timer.Stop();
            timer.Start();
        }
    }

    private void OnTimer(object? sender, EventArgs e)
    {
        // Two engines at once would share their files.
        if (root.IsLoaded && closing?.IsRunning == true)
        {
            return;
        }

        if (root.IsLoaded && view is null && newest?.IsRunning == true && waits++ < MaximumWaits)
        {
            return;
        }

        timer.Stop();
        closing = null;
        if (root.IsLoaded && view is null && fallback is null)
        {
            Open();
        }
    }

    private void Open()
    {
        var next = new FigureGame(style, isGolden());
        next.FirstPictureShown += () => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (ReferenceEquals(game, next))
            {
                progress.IsRunning = false;
            }
        });
        next.MuscleTapped += muscle => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (ReferenceEquals(game, next))
            {
                muscleTapped?.Invoke(muscle);
            }
        });
        if (frame is not null)
        {
            next.Show(frame);
        }

        game = next;
        view = newest = new StrideView();
        view.GameFaulted += OnGameFaulted;
        root.Insert(0, view);
        view.Start(next);
    }

    private void Close()
    {
        game = null;
        if (view is null)
        {
            return;
        }

        view.GameFaulted -= OnGameFaulted;
        view.Stop();
        root.Remove(view);
        closing = view;
        view = null;
    }

    // Stride draws nothing where a shader is missing, and carries on.
    private void OnShaderFailed(string message) => MainThread.BeginInvokeOnMainThread(() =>
    {
        if (game is not null)
        {
            OnGameFaulted(this, new InvalidOperationException(message));
        }
    });

    private void OnGameFaulted(object? sender, Exception error)
    {
        logger.LogError(error, "The 3D figure failed.");
        if (fallback is not null)
        {
            return;
        }

        Close();
        progress.IsRunning = false;
        fallback = new SkiaFigureRenderer(isGolden) { MuscleTapped = muscleTapped };
        root.Clear();
        root.Add(fallback.View);
        root.Add(new Label
        {
            // In full, also in a release, as long as this is a preview.
            Text = $"3D: {error}",
            FontSize = 11,
            MaxLines = 12,
            VerticalOptions = LayoutOptions.End,
        });
        if (frame is not null)
        {
            fallback.Render(frame);
        }
    }
}
