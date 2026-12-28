# UniFit.Maui.Figure3D

Draws the training figure with the [Stride](https://github.com/stride3d/stride) engine. A preview for Stride 4.6 on Windows.

- **Packages:** the nightly feed of Stride (`NuGet.config`), version `StrideVersion` in `Directory.Build.props`. Old nightlies get deleted from the feed. If the restore fails, enter a newer version there.
- **`Hosting`:** `Stride.Maui` is part of Stride, but not on the feed yet. These two files are an unchanged copy of `sources/plugins/Embedding/Stride.Maui` at commit 80b367d, MIT licence. Once there is a package, delete the folder and reference it.
- **Models:** `assets/figure` is embedded and read at run time by `GlbFile`. No Stride assets, no Game Studio.
- **Switching it off:** `-p:UseStride=false` builds the app with the 2D figure only.
