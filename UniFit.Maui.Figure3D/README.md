# UniFit.Maui.Figure3D

Draws the training figure with the [Stride](https://github.com/stride3d/stride) engine. A preview for Stride 4.6 on Windows (Direct3D 11), Android (Vulkan) and iOS (Vulkan through MoltenVK). Stride has no Mac Catalyst build, so the Mac keeps the 2D figure.

- **Packages:** the nightly feed of Stride (`NuGet.config`), version `StrideVersion` in `Directory.Build.props`. Old nightlies get deleted from the feed. If the restore fails, enter a newer version there.
- **`Hosting`:** `Stride.Maui` is part of Stride, but not on the feed yet. These files are a copy from `sources/plugins/Embedding` (`Stride.Maui` and `Shared`) at commit 80b367d, MIT licence. Only `StrideViewHandler.cs` differs: it no longer crashes when a page with a running game is left (see the comment there). Once there is a package, delete the folder and reference it.
- **Folders:** on Windows, Stride wants to write next to the program, which the Microsoft Store forbids. `EngineFolders` moves that to the cache folder of the app. Test a change there with an installed package, not only with `dotnet run`.
- **Touch:** `TurnGesture` decides with the first movement of a finger whether it turns the figure or scrolls the page. `FigureGame` finds a tapped muscle with `FigurePicker`, on the triangles that are drawn.
- **Models:** `assets/figure` is embedded and read at run time by `GlbFile`. No Stride assets, no Game Studio.
- **Switching it off:** `-p:UseStride=false` builds the app with the 2D figure only.
