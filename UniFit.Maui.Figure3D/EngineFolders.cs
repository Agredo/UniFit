#if WINDOWS
using System.Runtime.CompilerServices;
using Stride.Core;

namespace UniFit.Maui.Figure3D;

/// <summary>
/// On Windows, Stride creates its folders for caches next to the program. An app from the Microsoft Store
/// must not write there, so the engine would fail before it draws anything.
/// </summary>
internal static class EngineFolders
{
    private const string BaseDirectory = "APP_CONTEXT_BASE_DIRECTORY";

    /// <summary>
    /// Gives the engine <paramref name="folder"/> instead. Has to run before anything else of Stride, because
    /// the engine looks for its folders only once and offers no setting for them.
    /// </summary>
    public static void Use(string folder)
    {
        var program = AppContext.BaseDirectory;
        Directory.CreateDirectory(folder);
        AppContext.SetData(BaseDirectory, Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar);
        try
        {
            RuntimeHelpers.RunClassConstructor(typeof(PlatformFolders).TypeHandle);
        }
        finally
        {
            AppContext.SetData(BaseDirectory, program);
        }

        // The shaders come with the app and stay where they are. A full path replaces the folder before it.
        PlatformFolders.ApplicationDataSubDirectory = Path.Combine(program, "data");
    }
}
#endif
