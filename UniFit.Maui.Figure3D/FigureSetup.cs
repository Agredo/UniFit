using Stride.Maui;
using UniFit.Maui.Controls.Figure;
using UniFit.Services.Settings;

namespace UniFit.Maui.Figure3D;

public static class FigureSetup
{
    /// <summary>Offers the 3D figure in the settings and draws it where a view asks for it.</summary>
    public static MauiAppBuilder UseFigure3D(this MauiAppBuilder builder)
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
