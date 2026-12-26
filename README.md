# UniFit

Fitness-App ohne Geräte mit **.NET 11** und **.NET MAUI**. Du setzt dir ein Tagesziel wie „50 Situps am Stück“, UniFit plant den Weg dorthin und passt ihn nach jedem Training an. Alle Daten bleiben auf dem Gerät.

> Stand 0.1: Grundgerüst, Tagesziele, 44 animierte Übungen und 16 Pläne. Die Ernährung folgt.

## Architektur

```
UniFit.Maui            → App-Head: DI, Shell, Styles, Plattform-Code
UniFit.Maui.Views      → Seiten (XAML), Converter, {loc:Translate}
UniFit.Maui.Controls   → Custom Controls mit [BindableProperty], Figur und Renderer
UniFit.Maui.Services   → Plattform-Services (Timer)
UniFit.ViewModels      → Zustand und Commands, keine Logik
UniFit.Services        → Trainingslogik, Trainingsablauf, Texte, Einstellungen
UniFit.Data            → LiteDB und eingebaute Inhalte (JSON)
UniFit.Motion          → Bewegungsdaten und Skelett in 3D, ohne UI-Abhängigkeit
UniFit.Models          → Domänen-Modelle
UniFit.Tests           → xUnit v3
```

Paketversionen stehen zentral in `Directory.Build.props`.

## Bauen und testen

```bash
dotnet workload install maui
dotnet test --project UniFit.Tests/UniFit.Tests.csproj
dotnet build UniFit.Maui/UniFit.Maui.csproj -f net11.0-windows10.0.26100.0 -t:Run
dotnet build UniFit.Maui/UniFit.Maui.csproj -f net11.0-android -t:Run
```

## Die Figur: heute 2D, später 3D

`animations.json` beschreibt jede Übung in Metern und in 3D. Angegeben sind Becken, Wirbelsäule und die Ziele für Hände und Füße. `PoseSolver` berechnet daraus Ellbogen und Knie.

```
MotionClip → ClipSampler → PoseSolver → SkeletonPose (3D) → IFigureRenderer → View
```

Nur `IFigureRenderer` kennt eine Grafik-Engine. Für 3D sind zwei Dinge nötig:

1. `IFigureRenderer` und `IFigureRendererFactory` mit der neuen Engine umsetzen. `FigureFrame` liefert Gelenke, Ausrichtung der Körperteile, Muskeln und Kamera.
2. In `MauiProgram.RegisterControls` die Factory austauschen.

Übungen, Seiten und ViewModels bleiben unverändert.

## Trainingslogik

Alle Regeln stehen in `ProgressionService`.

| | Höchste Erfolgsaussicht | Möglichst schnell |
|---|---|---|
| Aufbautag | 4 Sätze mit 60 % des Maximums | 5 Sätze mit 70 % |
| Tag danach | 1 Satz mit 40 % | 2 Sätze mit 50 % |
| Neuer Test | nach 6 Aufbautagen | nach 4 Aufbautagen |

- Wer weniger als 5 saubere Wiederholungen schafft, trainiert zuerst eine leichtere Variante.
- „Über den Tag verteilt“ ist optional. Dann zählt die Tagessumme.
- Die Prozentwerte sind vorsichtige Faustregeln und stammen nicht aus Studien. Die Studien hinter den Grundsätzen stehen in `sources.json` und in der App unter „Wissenschaft“.

## Inhalte erweitern

| Was | Datei in `UniFit.Data/Content` |
|---|---|
| Übung | `exercises.json` und ein Clip mit derselben Id in `animations.json` |
| Plan | `plans.json` |
| Quelle | `sources.json` |

**Neue Sprache:** `Strings.<code>.resx` anlegen, den Code in `LocalizationService.SupportedLanguages` und in der Sprachauswahl ergänzen und die Texte in den JSON-Dateien hinzufügen.

## Datenschutz

UniFit ruft keine Daten aus dem Internet ab; Links zu Studien öffnen den Browser. Der Schalter „Online-Funktionen“ ist für die spätere Lebensmittelsuche vorbereitet und standardmäßig aus. Jede Online-Funktion muss `IAppSettings.OnlineAccess` prüfen.

## Hinweis

UniFit ersetzt keine ärztliche oder therapeutische Beratung.

## Lizenz

[MIT](LICENSE)
