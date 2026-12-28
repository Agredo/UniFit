using Microsoft.Extensions.Logging;
using Stride.Maui;
using UniFit.Maui.Controls.Figure;
using UniFit.Maui.Controls.Figure.Skia;
using UniFit.Services.Settings;

namespace UniFit.Maui.Figure3D;

public sealed class StrideFigureRendererFactory(IAppSettings settings, ILogger<StrideFigureRenderer> logger) : IFigureRendererFactory
{
    public IFigureRenderer Create(bool in3D) =>
        in3D && settings.Figure != FigureStyle.Flat
            ? new StrideFigureRenderer(settings.Figure, logger)
            : new SkiaFigureRenderer();
}

/// <summary>
/// Shows the figure in a Stride view. The engine only runs while the view is on screen. If it fails, the
/// 2D figure takes over and the reason stands below it.
/// </summary>
public sealed class StrideFigureRenderer : IFigureRenderer
{
    private readonly FigureStyle style;
    private readonly ILogger logger;
    private readonly StrideView strideView = new();
    private readonly Grid root = [];
    private SkiaFigureRenderer? fallback;
    private FigureGame? game;
    private FigureFrame? frame;

    public StrideFigureRenderer(FigureStyle style, ILogger logger)
    {
        this.style = style;
        this.logger = logger;
        strideView.GameFaulted += OnGameFaulted;
        strideView.GameStopped += OnGameStopped;
        strideView.Loaded += OnLoaded;
        strideView.Unloaded += OnUnloaded;
        root.Add(strideView);
    }

    public View View => root;

    public bool IsInteractive => true;

    /// <summary>Without its native view, every member of the Stride view that asks for the game throws.</summary>
    private bool HasNativeView => strideView.Handler?.PlatformView is not null;

    public void Render(FigureFrame next)
    {
        frame = next;
        game?.Show(next);
        fallback?.Render(next);
    }

    public void Dispose()
    {
        strideView.Loaded -= OnLoaded;
        strideView.Unloaded -= OnUnloaded;
        strideView.GameStopped -= OnGameStopped;
        strideView.GameFaulted -= OnGameFaulted;
        StopGame();
        fallback?.Dispose();
    }

    private void OnLoaded(object? sender, EventArgs e) => StartGame();

    // On Windows the native view stops its game when it leaves the screen, on Android it would run on.
    private void OnUnloaded(object? sender, EventArgs e)
    {
        game = null;
        StopGame();
    }

    private void StopGame()
    {
        if (HasNativeView)
        {
            strideView.Stop();
        }
    }

    // The view can be moved within the page, for example under a tour, or come back before the old game has
    // stopped. A stopped game cannot run again.
    private void OnGameStopped(object? sender, EventArgs e)
    {
        game = null;
        StartGame();
    }

    private void StartGame()
    {
        if (game is not null || fallback is not null || !strideView.IsLoaded || !HasNativeView || strideView.IsRunning)
        {
            return;
        }

        game = new FigureGame(style);
        if (frame is not null)
        {
            game.Show(frame);
        }

        strideView.Start(game);
    }

    private void OnGameFaulted(object? sender, Exception error)
    {
        logger.LogError(error, "The 3D figure failed.");
        game = null;
        if (fallback is not null)
        {
            return;
        }

        fallback = new SkiaFigureRenderer();
        root.Clear();
        root.Add(fallback.View);
        root.Add(new Label
        {
#if DEBUG
            Text = $"3D: {error}",
#else
            Text = $"3D: {error.Message}",
#endif
            FontSize = 11,
            MaxLines = 4,
            VerticalOptions = LayoutOptions.End,
        });
        if (frame is not null)
        {
            fallback.Render(frame);
        }
    }
}
