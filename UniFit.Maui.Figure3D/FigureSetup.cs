using System.Runtime.CompilerServices;
using Stride.Maui;
using UniFit.Maui.Controls.Figure;
using UniFit.Services.Settings;

namespace UniFit.Maui.Figure3D;

public static class FigureSetup
{
    // Stride needs Vulkan 1.3, which Android has from version 13 on, if the graphics chip can do it. The app
    // itself also runs on older devices.
#if ANDROID
    private const int AndroidApi = 33;
#elif IOS
    private const int IosVersion = 18;
#endif

    /// <summary>
    /// Offers the 3D figure in the settings and draws it where a view asks for it. Devices that are too old
    /// for Stride keep the 2D figure.
    /// </summary>
    public static MauiAppBuilder UseFigure3D(this MauiAppBuilder builder)
    {
        if (FindMissing() is { } missing)
        {
            builder.Services.AddSingleton<IFigureSupport>(new NoFigureSupport(missing));
            return builder;
        }

        return Register(builder);
    }

    private static (string Needs, string Has)? FindMissing()
    {
#if ANDROID
        const string Needs = "Android 13 + Vulkan 1.3";
        const int Vulkan13 = (1 << 22) | (3 << 12);
        var release = "Android " + global::Android.OS.Build.VERSION.Release;
        if (!OperatingSystem.IsAndroidVersionAtLeast(AndroidApi))
        {
            return (Needs, release);
        }

        var hasVulkan = global::Android.App.Application.Context.PackageManager?.HasSystemFeature("android.hardware.vulkan.version", Vulkan13) == true;
        return hasVulkan ? null : (Needs, $"{release} + Vulkan < 1.3");
#elif IOS
        return OperatingSystem.IsIOSVersionAtLeast(IosVersion) ? null : ($"iOS {IosVersion}", $"iOS {DeviceInfo.Current.VersionString}");
#else
        return null;
#endif
    }

    // On its own, so that an old device never loads anything of Stride.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static MauiAppBuilder Register(MauiAppBuilder builder)
    {
#if WINDOWS
        EngineFolders.Use(Path.Combine(FileSystem.CacheDirectory, "Stride"));
#endif
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<StrideView, FigureViewHandler>());
        builder.Services.AddSingleton<IFigureSupport, FigureSupport>();
        builder.Services.AddSingleton<IFigureRendererFactory, StrideFigureRendererFactory>();
        return builder;
    }

    private sealed class NoFigureSupport((string Needs, string Has) missing) : IFigureSupport
    {
        public bool Has3D => false;

        public (string Needs, string Has)? Missing => missing;
    }

    private sealed class FigureSupport : IFigureSupport
    {
        public bool Has3D => true;
    }
}
