# UniFit

[English](README.md) · **Deutsch**

Fitness-App für zu Hause, mit und ohne Geräte. Du startest einen Plan, auf Wunsch mit einem Ziel wie „50 Situps am Stück“. UniFit findet heraus, was du schaffst, und passt den Plan nach jedem Training an. Alle Daten bleiben auf dem Gerät.

Gebaut mit **.NET 11** und **.NET MAUI** für Android, iOS, Mac und Windows, auf Deutsch und Englisch.

> Stand 0.1: Pläne mit Zielen, 74 animierte Übungen zum Ansehen und Anhören, 20 fertige Pläne und eigene, Training mit Hanteln und Kettlebells, Erinnerungen, Profil, Statistik und Auszeichnungen. Die Ernährung folgt.

## Herunterladen

- **Android:** das signierte APK steht in den [GitHub Releases](https://github.com/Agredo/UniFit/releases/latest), ab Android 7.0. Für die 3D-Figur braucht es Android 13 mit Vulkan 1.3.
- **iPhone und iPad:** App Store, Beta-Versionen über TestFlight.
- **Windows:** das signierte MSIX-Bundle steht in den [GitHub Releases](https://github.com/Agredo/UniFit/releases/latest). Es lässt sich auch aus dem Quellcode bauen, siehe [Bauen und testen](#bauen-und-testen).

## So sieht es aus

Die Bilder zeigen Beispieldaten. iPhone und Android nebeneinander:

| | Heute | Übung | Training | Fortschritt |
|:---:|:---:|:---:|:---:|:---:|
| **iPhone** | <img src="docs/screenshots/ios/de/today.webp" width="200" alt="iPhone: Heute"> | <img src="docs/screenshots/ios/de/exercise.webp" width="200" alt="iPhone: Übung mit 3D-Figur"> | <img src="docs/screenshots/ios/de/workout.webp" width="200" alt="iPhone: Training mit 3D-Figur"> | <img src="docs/screenshots/ios/de/progress.webp" width="200" alt="iPhone: Fortschritt"> |
| **Android** | <img src="docs/screenshots/android/de/today.webp" width="200" alt="Android: Heute"> | <img src="docs/screenshots/android/de/exercise.webp" width="200" alt="Android: Übung mit 3D-Figur"> | <img src="docs/screenshots/android/de/workout.webp" width="200" alt="Android: Training mit 3D-Figur"> | <img src="docs/screenshots/android/de/progress.webp" width="200" alt="Android: Fortschritt"> |

Für die 3D-Figur braucht Android 13 mit Vulkan 1.3; ältere Geräte zeigen die 2D-Figur. In den Einstellungen gibt es männlich, weiblich und 2D. Die folgenden Bilder stammen aus der Android-App.

| Heute | Training | Fortschritt |
|:---:|:---:|:---:|
| <img src="docs/screenshots/de/today.webp" width="260" alt="Heute"> | <img src="docs/screenshots/de/workout.webp" width="260" alt="Training"> | <img src="docs/screenshots/de/progress.webp" width="260" alt="Fortschritt"> |

- **Heute** zeigt das eine Training, das ansteht, mit allen Übungen, Wiederholungen und Gewichten. Darunter steht zu jedem Ziel, wie weit du bist und wann die nächste Etappe kommt.
- **Training** führt Satz für Satz durch die Einheit. Die Figur macht die Bewegung vor, die arbeitenden Muskeln leuchten rot und orange. Danach gibst du an, wie viele es waren, und die nächste Einheit passt sich an.
- **Fortschritt** fasst Einheiten, Belastung, Ziele und Sätze pro Muskel zusammen und vergleicht deine Woche mit der Empfehlung der WHO.

| Übung ansehen und anhören | Fehler und Hinweise | Quelle nachschlagen |
|:---:|:---:|:---:|
| <img src="docs/screenshots/de/exercise.webp" width="260" alt="Übung ansehen und anhören"> | <img src="docs/screenshots/de/mistakes.webp" width="260" alt="Fehler und Hinweise"> | <img src="docs/screenshots/de/source.webp" width="260" alt="Quelle nachschlagen"> |

- **Nach Körperteil suchen:** Tipp auf einen Muskel der Figur, und die Liste zeigt die passenden Übungen. Regionen wie Rücken oder Beine und alles, was dein Plan auslässt, stehen als Filter darunter.
- **Vorlesen:** Jede Übung lässt sich komplett oder ab einem Abschnitt vorlesen, auf Wunsch automatisch beim Öffnen. Der Abschnitt, der gerade gelesen wird, ist hervorgehoben.
- **Erklärung:** Ausführung, Atmung, häufige Fehler und je ein Hinweis für den Einstieg und für Fortgeschrittene.
- **Forschung:** Jede Aussage nennt ihre Studie. Ein Tipp darauf zeigt das Ergebnis, den Link zur Studie und alle Übungen, die dazu passen.

| Pläne | Ausrüstung | Auszeichnungen |
|:---:|:---:|:---:|
| <img src="docs/screenshots/de/plans.webp" width="260" alt="Pläne"> | <img src="docs/screenshots/de/equipment.webp" width="260" alt="Ausrüstung"> | <img src="docs/screenshots/de/badges.webp" width="260" alt="Auszeichnungen"> |

- **Pläne:** 20 fertige Pläne von Bauch in 10 Minuten bis Langhantel. Für einen eigenen Plan macht UniFit einen Vorschlag nach Schwerpunkten, Zielen, Zeit und Ausrüstung, oder du stellst ihn selbst zusammen. Die Übersicht zeigt zu jeder Übung Start, heutigen Stand und Ziel. Fehlt ein Körperteil, schlägt UniFit Übungen dafür vor.
- **Startwerte:** UniFit nimmt, was du zuletzt geschafft hast oder selbst einträgst. Sonst misst es der erste Satz: bei Übungen mit dem eigenen Körper bis kurz vor Schluss, bei Gewichten über „Leicht“, „Passt“ oder „Schwer“. Wer feste Zahlen will, schaltet das Anpassen aus.
- **Ausrüstung:** Du trägst ein, was zu Hause liegt. UniFit schlägt nur Gewichte vor, die du wirklich zusammenstellen kannst.
- **Auszeichnungen** belohnen Regelmäßigkeit. Punkte sind pro Tag begrenzt, damit sich zu viel Training nicht lohnt.

## Architektur

```
UniFit.Maui            → App-Head: DI, Shell, Styles, Plattform-Code
UniFit.Maui.Views      → Seiten (XAML), Converter, {loc:Translate}
UniFit.Maui.Controls   → Custom Controls mit [BindableProperty], Figur und Renderer
UniFit.Maui.Figure3D   → 3D-Figur mit Stride, Windows, Android und iOS (Vorschau)
UniFit.Maui.Services   → Plattform-Services (Timer, Benachrichtigungen, Sprachausgabe)
UniFit.ViewModels      → Zustand und Commands, keine Logik
UniFit.Services        → Trainingslogik, Trainingsablauf, Texte, Einstellungen
UniFit.Data            → LiteDB und eingebaute Inhalte (JSON)
UniFit.Motion          → Bewegungsdaten und Skelett in 3D, ohne UI-Abhängigkeit
UniFit.Models          → Domänen-Modelle
AgredoApplication.SportScience → Sportwissenschaftliche Formeln, wiederverwendbar und ohne Abhängigkeiten
UniFit.Tests           → xUnit v3
```

Paketversionen stehen zentral in `Directory.Build.props`.

## Bauen und testen

```bash
dotnet workload install maui
dotnet test --project UniFit.Tests/UniFit.Tests.csproj
dotnet run --project UniFit.Maui/UniFit.Maui.csproj -f net11.0-windows10.0.26100.0 -p:BundleWindowsRuntime=true
dotnet build UniFit.Maui/UniFit.Maui.csproj -f net11.0-android -t:Run
```

Für ein signiertes Android-APK den Keystore nach `UniFit.Maui/unifit.keystore` legen (Alias `unifit`) und `pwsh -File scripts/build-android.ps1` mit gesetztem `UNIFIT_KEYSTORE_PASSWORD` ausführen. Das Skript schreibt `dist/UniFit-<version>-android.apk`.

## Die Figur

`animations.json` beschreibt jede Übung in Metern und in 3D. Angegeben sind Becken, Wirbelsäule und die Ziele für Hände und Füße. `PoseSolver` berechnet daraus Ellbogen und Knie.

```
MotionClip → ClipSampler → PoseSolver → SkeletonPose (3D) → IFigureRenderer → View
```

Nur `IFigureRenderer` kennt eine Grafik-Engine. Für eine weitere sind zwei Dinge nötig:

1. `IFigureRenderer` und `IFigureRendererFactory` mit der neuen Engine umsetzen. `FigureFrame` liefert Gelenke, Ausrichtung der Körperteile, Muskeln und Kamera.
2. Die Factory registrieren, so wie `UseFigure3D`.

Übungen, Seiten und ViewModels bleiben unverändert.

### Die 3D-Figur

Unter Windows, Android und iOS zeigen die Übungs- und die Trainingsseite eine 3D-Figur, gezeichnet von Stride 4.6 innerhalb von MAUI. Sie ist eine Vorschau mit Nightly-Paketen, Einzelheiten stehen in `UniFit.Maui.Figure3D/README.md`. Listen und der Mac behalten die 2D-Figur. In den Einstellungen wählst du zwischen männlich, weiblich und 2D. Seitlich ziehen dreht die Figur, nach oben oder unten scrollt die Seite. Nötig sind Android 13 mit Vulkan 1.3 oder iOS 18. Andere Geräte zeigen 2D, und die Einstellungen nennen den Grund.

```
MotionClip → PoseSolver → SkeletonPose → FigureRig    → Knochen der Figur
                                       → EquipmentRig → Gewichte, Bank, Stange, Wand
```

Die Modelle liegen in `assets/figure` und hängen nicht von Stride ab:

- **`unifit-figure-male.glb`, `unifit-figure-female.glb`:** Beide haben dasselbe Skelett, daher passt jede Übung zu beiden. Knochen heißen wie die Werte von `Segment`, dazu kommen zwei für die Finger jeder Hand. Sie sind nicht verschachtelt. Muskeln sind eigene Materialien und heißen wie die Werte von `Muscle`. Zum Hervorheben tauschst du das Material.
- **`unifit-equipment.glb`:** Kurzhantel, Langhantel, SZ-Stange, Kettlebell, Bank, Kasten, Klimmzugstange, Wand und Boden, je ein Knoten.
- **Achsen und Einheiten** sind die von `UniFit.Motion`: Meter, x = Blickrichtung, y = oben, z = rechte Körperseite.

Die Modelle werden per Skript erzeugt und stehen unter der Lizenz dieses Repositorys. Um sie zu ändern, bearbeitest du `sculpt.py` oder `equipment.py` und startest:

```
pip install -r tools/figure3d/requirements.txt
python tools/figure3d/build.py
```

In einer Übung darf nichts durch etwas anderes hindurchgehen. `ClearanceTests` prüft das mit einfachen Formen. Für eine neue Bewegung misst `python tools/figure3d/clearance.py <id>` beide vollständigen Figuren auf den Millimeter, und `loosen.py <id>` verschiebt die Posen so wenig wie möglich, bis alles frei ist. Es kennt nur Abstände, prüfe danach also die Technik. Mit `"lift"` nehmen Hände, Füße, Becken oder Wirbelsäule auf dem Weg zur nächsten Pose einen Umweg, zum Beispiel eine Langhantel um die Knie.

## Trainingslogik

Ein Plan nennt Übungen und Runden. `WorkoutPlanner` macht daraus die Zahlen für diesen Menschen, in dieser Reihenfolge:

1. Ein **Ziel** auf die Übung gibt die Wiederholungen oder das Gewicht vor.
2. Der **Verlauf** der letzten sechs Wochen: Gelingt ein Training, wird es beim nächsten Mal etwas mehr, sonst nicht (`RepProgression`, `LoadProgression`).
3. Was man **selbst einträgt**, solange danach noch nichts trainiert wurde.
4. Sonst **misst** es der erste Satz: ohne Gewicht bis etwa zwei Wiederholungen vor Schluss, mit Gewicht über „Leicht“, „Passt“ oder „Schwer“. Der `WorkoutRunner` passt die restlichen Sätze sofort an.

Bei Plänen mit festen Zahlen („An meine Leistung anpassen“ ist aus) gilt nur, was im Plan steht. Yoga behält seine Zeiten immer.

Die Regeln für Ziele stehen in `ProgressionService`.

| | Sicher | Schnell |
|---|---|---|
| Aufbautag | 60 % des Maximums | 70 % |
| Tag danach | 1 Satz mit 40 % | 2 Sätze mit 50 % |
| Neuer Test | nach 6 Aufbautagen | nach 4 Aufbautagen |

- Wer weniger als 5 saubere Wiederholungen schafft, trainiert zuerst eine leichtere Variante.
- Ziele mit Gewicht, etwa „10 Ausfallschritte mit 2 × 15 kg“, plant `WeightProgressionService`: jeden zweiten Tag eine Einheit, erst mehr Wiederholungen, dann das nächste Gewicht, das du hast. Erreicht ist das Ziel mit einem vollen Satz beim Zielgewicht. Bei einseitigen Übungen zählt die schwächere Seite.
- Wie viele Sätze es an einem Aufbautag sind, sagt der Plan.
- Ältere Ziele, die „über den Tag verteilt“ sind, laufen weiter. Bei ihnen zählt die Tagessumme.
- Die Prozentwerte sind vorsichtige Faustregeln und stammen nicht aus Studien. Die Studien hinter den Grundsätzen stehen in `sources.json` und in der App unter „Wissenschaft“.

## Eigene Pläne

- `PlanSuggestionService` stellt aus bis zu drei Schwerpunkten, Zielen, Niveau, Tagen und Minuten einen Plan zusammen. Ziele stehen in jedem Training vorn. Mit genug Tagen bekommt jeder Schwerpunkt eigene Trainings, sonst teilen sie sich jedes. Ab vier Krafttagen wechseln sich Ober- und Unterkörper ab.
- `PlanGapService` findet Muskeln, die ein Plan auslässt, und möglichst wenige Übungen dafür, die mit der Ausrüstung gehen. Rücken, Brust, Beine und Bauch brauchen eine eigene Übung, bei den übrigen Regionen zählt auch Mithelfen.
- `WorkoutTimeEstimator` schätzt die Dauer aus dem Tempo der Animation, 10 Sekunden Vorbereitung pro Satz und den Pausen. Nach drei vollständigen Trainings folgt die Schätzung den gemessenen Zeiten. Die Zahlen sind eigene Annahmen.
- `PlanEditorService` hält den Entwurf. Eingebaute Pläne werden beim Bearbeiten kopiert.
- `PlanFlow` stellt die Fragen beim Erstellen, Starten und Beenden, damit kein Fortschritt versehentlich verloren geht.
- Eigene Pläne liegen als `UserPlan` in LiteDB und laufen über denselben Code wie die eingebauten.

## Hanteln und Gewichte

Unter „Ausrüstung“ trägt man ein, was zu Hause liegt: Hanteln, Stangen und Scheiben mit Gewicht und Anzahl, dazu Bank, Ablage und Klimmzugstange.

| Klasse | Aufgabe |
|---|---|
| `PlateCalculator` (SportScience) | findet alle Gewichte, die sich gleichmäßig auflegen lassen |
| `Inventory` | welche Gewichte und Übungen mit der Ausrüstung gehen |
| `LoadProgression` | erst mehr Wiederholungen, dann das nächste vorhandene Gewicht |
| `WorkoutStarter` | setzt beim Start Gewicht und Umfang aus der letzten Einheit |
| `WeightRig` (Motion) | legt die Gewichte in die Hände der Figur, unabhängig vom Zeichnen |

- Ist der Sprung zum nächsten Gewicht größer als 20 %, verlangt UniFit vorher mehr Wiederholungen. Das ist eine eigene Festlegung.
- Eine neue Übung mit Gewicht braucht in `exercises.json` `load` und bei Bedarf `needs`, in `animations.json` `held`.
- Kniebeuge und Bankdrücken mit der Langhantel setzen eine Ablage voraus.

## Profil und Statistik

Alle Angaben unter „Über mich“ sind freiwillig. `AgredoApplication.SportScience` rechnet mit dem, was da ist, und nennt sonst die fehlenden Angaben. Das Paket kennt UniFit nicht, Aufbau und Erweiterung stehen in seinem [README](AgredoApplication.SportScience/README.md).

| Klasse in `UniFit.Services` | Aufgabe |
|---|---|
| `ProfileService` | Angaben und Gewichtsverlauf in LiteDB |
| `StatisticsService` | wendet die Formeln auf die gespeicherten Trainings an |
| `ExerciseEffort` | ordnet Übungen und Antworten den Tabellenwerten zu |

Zwei Zuordnungen in `ExerciseEffort` sind eigene Festlegungen und stammen nicht aus Studien: welcher MET-Wert für welche Übungsart gilt und welche Zahl hinter „Leicht“, „Genau richtig“ und „Sehr schwer“ steht.

## Erster Start und Tutorials

Alle drei Frameworks lassen sich auch in anderen Apps verwenden:

- [AgredoApplication.Maui.Onboarding](https://github.com/Agredo/AgredoApplication.Maui.Onboarding): die Fragen beim ersten Start
- [AgredoApplication.Maui.Tutorial](https://github.com/Agredo/AgredoApplication.Maui.Tutorial): die Tour, Tipps im passenden Moment und die ersten Schritte
- [AgredoApplication.Maui.WhatsNew](https://github.com/Agredo/AgredoApplication.Maui.WhatsNew): der Dialog, der nach einem Update zeigt, was neu ist

Was UniFit daraus macht, steht in `UniFit.Services/Guidance`:

| Klasse | Aufgabe |
|---|---|
| `WelcomeFlow` | die Fragen |
| `StarterPlans` | schlägt Pläne vor, die zu Antworten und Ausrüstung passen |
| `WelcomeService` | richtet die App mit den Antworten ein und lässt alle in Ruhe, die schon trainieren |
| `UniFitTutorials` | Tour, Tipps und erste Schritte |
| `GuidanceEvents` | was die App an die Tutorials meldet |
| `whats-new.json` | die Neuigkeiten; ein Test schlägt fehl, wenn die Version der App keine hat |

`GuidanceSetup` im App-Projekt gibt ihnen das Aussehen von UniFit.

## Übungen verstehen und vorlesen

`GuidePresenter` baut aus `exercises.json`, `guides.json` und `facts.json` die Abschnitte einer Übung: Überblick, Ausführung, Atmung, Fehler, Hinweise für Einstieg und Fortgeschrittene, Forschung. Dieselben Abschnitte werden angezeigt und vorgelesen.

- `GuideReader` liest Abschnitt für Abschnitt und startet auf Wunsch von selbst.
- `ISpeechOutput` ist die einzige Stelle, die eine Stimme kennt. Für ein eigenes Sprachmodell genügt eine neue Umsetzung und eine Zeile in `MauiProgram`.
- Jede Aussage in `facts.json` nennt eine Studie aus `sources.json`. Die Tests prüfen das.

## Punkte und Auszeichnungen

- Beides wird jedes Mal aus dem Trainingsverlauf berechnet. Gespeichert wird nur der Verlauf.
- Punkte sind pro Tag begrenzt, damit sich zu viel Training nicht lohnt.
- Die Serie zählt Wochen mit erreichtem Wochenziel. Ruhetage unterbrechen sie nicht.
- Eine neue Auszeichnung ist ein Eintrag in `Achievements.All` und zwei Texte.

## Erinnerungen

`ReminderService` plant bis zu 60 einzelne Benachrichtigungen im Voraus. Bei jedem Öffnen der Startseite und nach jedem Training plant er neu. So entfällt die Erinnerung, wenn für heute alles erledigt ist.

| Plattform | Umsetzung von `INotificationScheduler` | Grenzen |
|---|---|---|
| Android | `AlarmManager`, übersteht Neustart und Zeitumstellung | kann einige Minuten später kommen |
| iOS, Mac | `UNUserNotificationCenter` | höchstens 64 geplante pro App |
| Windows | geplante Toasts | keine bekannt |

Wird die App lange nicht geöffnet, enden die Erinnerungen, sobald die geplanten aufgebraucht sind.

## Automatische Prüfungen

- `build.yml`: Tests sowie Builds für Android und Windows. iOS und Mac werden nur kompiliert, weil die GitHub-Rechner nicht immer das passende Xcode haben.
- `smoke.yml`: startet die App im Android-Emulator, klickt sich durch Ziel, Training, Plan und Erinnerung und speichert Screenshots. Unter Windows bedient `windows.ps1` Ziel und Erinnerung über die Bedienungshilfen und prüft den zweiten Start.
- Die Bilder der READMEs macht `screenshots.py`. Dafür `smoke.yml` von Hand mit der Option „screenshots“ starten. Die App zeichnet die Beispieldaten dabei selbst auf.
- `android-release.yml` (Workflow **Release**): baut das signierte Android-APK und das signierte Windows-MSIX-Bundle (`x64` + `arm64`, mit `.msixupload` und `.cer`) und hängt beides an ein GitHub-Release, wenn ein Tag wie `v0.1.4` gepusht oder der Workflow von Hand gestartet wird. Die Secrets heißen `UNIFIT_KEYSTORE_BASE64`, `UNIFIT_KEYSTORE_PASSWORD`, `WINDOWS_CERTIFICATE_BASE64` und `WINDOWS_CERTIFICATE_PASSWORD`.

## Inhalte erweitern

| Was | Datei in `UniFit.Data/Content` |
|---|---|
| Übung | `exercises.json` und ein Clip mit derselben Id in `animations.json` |
| Plan | `plans.json` |
| Fehler und Hinweise zu einer Übung | `guides.json` |
| Aussage aus der Forschung | `facts.json`, mit der Id der Quelle |
| Quelle | `sources.json` |

**Neue Sprache:** `Strings.<code>.resx` anlegen, den Code in `LocalizationService.SupportedLanguages` und in der Sprachauswahl ergänzen und die Texte in den JSON-Dateien hinzufügen.

## Datenschutz

UniFit ruft keine Daten aus dem Internet ab; Links zu Studien öffnen den Browser. Die einzige Ausnahme ist der Store, wenn jemand UniFit unterstützen möchte (siehe Unterstützung). Der Schalter „Online-Funktionen“ ist für die spätere Lebensmittelsuche vorbereitet und standardmäßig aus. Jede Online-Funktion muss `IAppSettings.OnlineAccess` prüfen.

**Datensicherung:** In den Einstellungen speicherst du alles in einer JSON-Datei und spielst sie auf demselben oder einem anderen Gerät wieder ein, auch unter einem anderen System. Das Einspielen ersetzt die vorhandenen Daten, ganz oder gar nicht. Die Datei ist nicht verschlüsselt. Neue Datenarten gehören in `BackupContent`, ein Test achtet darauf.

**Geräte abgleichen:** Zwei Geräte im selben Netzwerk tauschen ihre Daten direkt aus, verschlüsselt und ohne Server ([AgredoApplication.Maui.Nearby](https://github.com/Agredo/AgredoApplication.Maui.Nearby)). Sie sind nur sichtbar, solange die Seite „Geräte abgleichen“ offen ist, und werden einmal über eine Nummer gekoppelt.

- **Zusammenführen:** Beide haben danach alles von beiden. Wurde dasselbe auf beiden geändert, gilt die neuere Änderung. Gelöschtes bleibt gelöscht, außer das andere Gerät hat es danach noch geändert. Es kann nur ein Plan laufen, der mit mehr erledigten Trainings bleibt.
- **Ersetzen:** Ein Gerät bekommt genau den Stand des anderen. Der Rest bleibt, wie er ist.
- Vor dem Abgleich wählst du, was dazugehört: alles oder nur Trainings, Ziele, Pläne, Profil und Gewicht, Ausrüstung, Erinnerungen oder Einstellungen.
- Das andere Gerät muss jedem Abgleich zustimmen, denn gekoppelt sein kann auch das Handy eines Freundes.
- Eine eingespielte Sicherung gilt als alt: Beim Zusammenführen gewinnt, was auf dem anderen Gerät danach geändert oder gelöscht wurde.

**Teilen:** Eigene Pläne und die Ausrüstung lassen sich einzeln weitergeben, als Datei oder direkt an ein Gerät in der Nähe. Beim Empfänger kommt nur dazu, was er noch nicht hat, ersetzt wird nichts. Aufgenommen wird eine Datei über das Datei-Symbol oben unter Pläne oder Ausrüstung.

Die Regeln stehen in `SyncMerger` und `SharingService`. Neue Datenarten brauchen dort einen Eintrag in `PartOf`, ein Test achtet darauf. Den Zeitpunkt jeder Änderung merkt sich `LiteDbRepository` selbst.

## UniTracks

Wenn du auf demselben Gerät auch unsere App [UniTracks](https://github.com/Agredo/UniTracks) nutzt, können deine UniFit-Trainings dort als Punkte mitzählen. Hast du UniTracks installiert, erscheint in den Einstellungen der Schalter „Punkte für UniTracks“. Er ist standardmäßig aus. UniTracks muss mindestens Version 0.6.1 sein und einmal geöffnet worden sein.

- Ist der Schalter an, gibt UniFit fertige Trainings weiter, damit sie in UniTracks Münzen und XP bringen – auch die schon erledigten. Weitergegeben werden nur Datum, Dauer und eine zufällige Nummer; keine Übungen, Gewichte oder Körperdaten.
- Alles bleibt auf dem Gerät, über [AgredoApplication.Maui.AppBridge](https://github.com/Agredo/AgredoApplication.Maui.AppBridge). Auf iPhone und iPad nutzen beide Apps die App Group `group.com.agredoapplication.shared`, auf Android einen Content Provider, der nur Apps mit demselben Signaturschlüssel antwortet, und auf Windows einen gemeinsamen Ordner desselben Herausgebers. Nichts davon geht ins Internet.
- Schaltest du es aus, löscht UniFit seine Liste. Was UniTracks schon gezählt hat, bleibt dort, bis du es in UniTracks löschst.

Die Umsetzung steckt in `UniTracksLink`; die Datenschutzerklärung steht in [docs/privacy-policy.md](docs/privacy-policy.md).

## Unterstützung

Alle Funktionen sind für alle kostenlos. Wer mag, unterstützt UniFit in den Einstellungen, einmal (klein, mittel, groß) oder als Abo (monatlich, jährlich). Als Dankeschön gibt es ein Abzeichen im Profil und eine goldene Figur, die sich abschalten lässt.

- **Stores:** `SupportStore` verkauft über den App Store (iPhone, iPad, Mac) und den Microsoft Store, mit [Plugin.InAppBilling](https://github.com/jamesmontemagno/InAppBillingPlugin). Unter Android gibt es noch keinen Store, dort ist die Seite ausgeblendet.
- **Produkte:** `SupportProduct.All`. Die Kennungen sind die aus dem Partner Center; in App Store Connect steht `com.agredoapplication.unifit.` davor.
- **Merken:** Einmalige Unterstützungen merken sich die Stores nicht. `SupportMemory` speichert sie auf dem Gerät, und sie gehören zur Datensicherung und zum Abgleich der Einstellungen. Ein Abo zählt bis zum Ende des bezahlten Zeitraums, dazu sieben Tage für Geräte, die offline waren.
- **Kontakt zum Store:** wenn die Seite geöffnet wird, und beim Start der App nur dann, wenn ein bezahlter Zeitraum abgelaufen ist oder ein Kauf auf eine Freigabe wartet.
- **Ausprobieren:** Ein Debug-Build für Windows, der nicht aus einem Paket kommt, benutzt einen nachgeahmten Store. Dort wird nichts bezahlt. Auf Apple-Geräten geht es mit einem Sandbox-Konto.

## Hinweis

UniFit ersetzt keine ärztliche oder therapeutische Beratung.

## Lizenz

[MIT](LICENSE)

Die App listet unter Einstellungen → Lizenzen auf, was in ihr steckt. Die Liste ist `licenses.json`, erzeugt mit `tools/licenses`:

1. Unter Windows, Linux und auf einem Mac: die App wiederherstellen (`restore`), dann `python tools/licenses/collect.py raw-<system>.json`.
2. `python tools/licenses/build.py raw-*.json`. Das Skript hält bei Paketen an, die noch nicht in `entries.json` stehen.

Ein Test schlägt fehl, wenn ein Projekt ein Paket benutzt, das nicht in der Liste steht.
