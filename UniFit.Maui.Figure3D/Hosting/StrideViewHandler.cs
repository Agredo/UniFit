// Copyright (c) .NET Foundation and Contributors (https://dotnetfoundation.org/ & https://stride3d.net)
// Distributed under the MIT license. See the LICENSE.md file in the project root for more information.

using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Handlers;
using Stride.Engine;
#if STRIDE_MAUI_WINDOWS
using NativeStrideView = Stride.WinUI.StrideView;
#elif STRIDE_PLATFORM_ANDROID
using NativeStrideView = Stride.Maui.Platforms.Android.StrideSurfaceView;
#elif STRIDE_PLATFORM_IOS
using NativeStrideView = Stride.Maui.Platforms.iOS.StrideMetalView;
#else
#error A supported MAUI platform (Windows, Android or iOS) is required.
#endif

namespace Stride.Maui;

/// <summary>
/// Connects a <see cref="StrideView"/> to its platform-specific native view.
/// </summary>
public partial class StrideViewHandler : ViewHandler<StrideView, NativeStrideView>
{
    /// <summary>
    /// The property mapper of <see cref="StrideViewHandler"/>.
    /// </summary>
    public static readonly IPropertyMapper<StrideView, StrideViewHandler> StrideMapper = new PropertyMapper<StrideView, StrideViewHandler>(ViewMapper)
    {
        [nameof(StrideView.Game)] = MapGame,
        [nameof(StrideView.InitializeDatabase)] = MapInitializeDatabase,
    };

    private Game? pendingGame;
    private Game? startedGame;
    private Exception? lastError;

    /// <summary>
    /// Initializes a new instance of the <see cref="StrideViewHandler"/> class.
    /// </summary>
    public StrideViewHandler()
        : base(StrideMapper)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StrideViewHandler"/> class.
    /// </summary>
    public StrideViewHandler(IPropertyMapper? mapper, CommandMapper? commandMapper = null)
        : base(mapper ?? StrideMapper, commandMapper)
    {
    }

    // UniFit: PlatformView and VirtualView of ViewHandler<,> throw instead of returning null. MAUI clears
    // PlatformView before it calls DisconnectHandler, so leaving a page with a running game crashed the app.
    private NativeStrideView? NativeView => ((ElementHandler)this).PlatformView as NativeStrideView;

    private StrideView? View => ((ElementHandler)this).VirtualView as StrideView;

    /// <summary>
    /// Gets a value indicating whether a game is currently running.
    /// </summary>
    public bool IsRunning => NativeView?.IsRunning ?? false;

    /// <summary>
    /// Gets the game currently hosted by the control, or <see langword="null"/>.
    /// </summary>
    public Game? CurrentGame => NativeView?.CurrentGame ?? pendingGame;

    /// <summary>
    /// Gets the last exception that stopped the game, or <see langword="null"/>.
    /// </summary>
    public Exception? LastError => NativeView?.LastError ?? lastError;

    /// <summary>
    /// Stops the running game.
    /// </summary>
    public void StopGame()
    {
        RunOnMainThread(() =>
        {
            pendingGame = null;
            NativeView?.Stop();
        });
    }

    /// <summary>
    /// Maps the <see cref="StrideView.Game"/> property to the native view.
    /// </summary>
    public static void MapGame(StrideViewHandler handler, StrideView view)
    {
        RunOnMainThread(handler.UpdateGame);
    }

    /// <summary>
    /// Maps the <see cref="StrideView.InitializeDatabase"/> property to the native view.
    /// </summary>
    public static void MapInitializeDatabase(StrideViewHandler handler, StrideView view)
    {
        RunOnMainThread(() =>
        {
            if (handler.NativeView is { } platformView)
                platformView.InitializeDatabase = view.InitializeDatabase;
        });
    }

    /// <inheritdoc/>
    protected override NativeStrideView CreatePlatformView() => new();

    /// <inheritdoc/>
    protected override void ConnectHandler(NativeStrideView platformView)
    {
        base.ConnectHandler(platformView);

        platformView.GameStarted += OnPlatformGameStarted;
        platformView.GameStopped += OnPlatformGameStopped;
        platformView.GameFaulted += OnPlatformGameFaulted;
    }

    /// <inheritdoc/>
    protected override void DisconnectHandler(NativeStrideView platformView)
    {
        pendingGame = null;
        startedGame = null;
        platformView.GameStarted -= OnPlatformGameStarted;
        platformView.GameStopped -= OnPlatformGameStopped;
        platformView.GameFaulted -= OnPlatformGameFaulted;

        if (View is { } virtualView && virtualView.Game != null)
            virtualView.Game = null;
        if (platformView.IsRunning || platformView.CurrentGame != null)
            platformView.Stop();

        base.DisconnectHandler(platformView);
    }

    private static void RunOnMainThread(Action action)
    {
        if (MainThread.IsMainThread)
            action();
        else
            MainThread.BeginInvokeOnMainThread(action);
    }

    private void UpdateGame()
    {
        var platformView = NativeView;
        var game = View?.Game;
        if (platformView == null)
            return;

        if (game == null)
        {
            pendingGame = null;
            platformView.Stop();
            return;
        }

        // A Game instance cannot run again after it stopped: the native view disposed it.
        if (ReferenceEquals(game, startedGame))
            return;

        if (platformView.IsRunning || platformView.CurrentGame != null)
        {
            pendingGame = game;
            platformView.Stop();
            return;
        }

        StartPlatformGame(platformView, game);
    }

    private void StartPlatformGame(NativeStrideView platformView, Game game)
    {
        if (View is { } view)
            platformView.InitializeDatabase = view.InitializeDatabase;

        try
        {
            platformView.Start(game);
            startedGame = game;
        }
        catch (Exception e)
        {
            startedGame = null;
            lastError = e;
            View?.RaiseGameFaulted(e);
        }
    }

    private void OnPlatformGameStarted(object? sender, EventArgs e)
    {
        lastError = null;
        View?.RaiseGameStarted();
    }

    private void OnPlatformGameStopped(object? sender, EventArgs e)
    {
        var platformView = NativeView;
        var pending = pendingGame;
        pendingGame = null;
        if (pending != null && platformView != null && ReferenceEquals(View?.Game, pending))
        {
            StartPlatformGame(platformView, pending);
            return;
        }

        if (platformView != null && !platformView.IsRunning && platformView.CurrentGame == null)
        {
            var virtualView = View;
            if (virtualView != null && startedGame != null && ReferenceEquals(virtualView.Game, startedGame))
                virtualView.Game = null;
            startedGame = null;
        }

        View?.RaiseGameStopped();
    }

    private void OnPlatformGameFaulted(object? sender, Exception error)
    {
        lastError = error;
        View?.RaiseGameFaulted(error);
    }
}
