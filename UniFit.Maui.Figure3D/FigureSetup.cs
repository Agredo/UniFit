using System.Runtime.CompilerServices;
using Stride.Maui;
using UniFit.Maui.Controls.Figure;
using UniFit.Services.Settings;

namespace UniFit.Maui.Figure3D;

public static class FigureSetup
{
    // What the packages of Stride are built for. The app itself also runs on older devices.
    private const int AndroidApi = 33;
    private const int IosVersion = 18;

    /// <summary>
    /// Offers the 3D figure in the settings and draws it where a view asks for it. Devices that are too old
    /// for Stride keep the 2D figure.
    /// </summary>
    public static MauiAppBuilder UseFigure3D(this MauiAppBuilder builder)
    {
        var isTooOld = (OperatingSystem.IsAndroid() && !OperatingSystem.IsAndroidVersionAtLeast(AndroidApi))
            || (OperatingSystem.IsIOS() && !OperatingSystem.IsIOSVersionAtLeast(IosVersion));
        return isTooOld ? builder : Register(builder);
    }

    // On its own, so that an old device never loads anything of Stride.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static MauiAppBuilder Register(MauiAppBuilder builder)
    {
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<StrideView, StrideViewHandler>());
        builder.Services.AddSingleton<IFigureSupport, FigureSupport>();
        builder.Services.AddSingleton<IFigureRendererFactory, StrideFigureRendererFactory>();
        return builder;
    }

    private sealed class FigureSupport : IFigureSupport
    {
        public bool Has3D => true;
    }
}
