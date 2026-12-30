using Stride.Maui;
#if WINDOWS
using NativeView = Stride.WinUI.StrideView;
#elif ANDROID
using NativeView = Stride.Maui.Platforms.Android.StrideSurfaceView;
#else
using NativeView = Stride.Maui.Platforms.iOS.StrideMetalView;
#endif

namespace UniFit.Maui.Figure3D;

/// <summary>A Stride view that shares its touches with the page around it, see <see cref="TurnGesture"/>.</summary>
internal sealed class FigureViewHandler : StrideViewHandler
{
    protected override void ConnectHandler(NativeView platformView)
    {
        base.ConnectHandler(platformView);
        TurnGesture.Attach(platformView);
    }
}
