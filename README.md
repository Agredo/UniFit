# UniFit

**English** · [Deutsch](README.de.md)

A fitness app for training at home, with or without equipment. You start a plan, with a goal such as “50 sit-ups in one go” if you like. UniFit finds out what you can do and adjusts the plan after every workout. All data stays on your device.

Built with **.NET 11** and **.NET MAUI** for Android, iOS, Mac and Windows, in English and German.

> Version 0.1: plans with goals, 74 animated exercises to watch and listen to, 20 ready-made plans and your own, training with dumbbells, barbells and kettlebells, reminders, profile, statistics and badges. Nutrition comes next.

## Download

- **Android:** the signed APK is in [GitHub Releases](https://github.com/Agredo/UniFit/releases/latest), for Android 7.0 or newer. The 3D figure needs Android 13 with Vulkan 1.3.
- **iPhone and iPad:** App Store, beta versions through TestFlight.
- **Windows:** the signed MSIX bundle is in [GitHub Releases](https://github.com/Agredo/UniFit/releases/latest). It can also be built from source, see [Build and test](#build-and-test).

## What it looks like

The pictures show example data. iPhone and Android side by side:

| | Today | Exercise | Workout | Progress |
|:---:|:---:|:---:|:---:|:---:|
| **iPhone** | <img src="docs/screenshots/ios/en/today.webp" width="200" alt="iPhone: Today"> | <img src="docs/screenshots/ios/en/exercise.webp" width="200" alt="iPhone: exercise with 3D figure"> | <img src="docs/screenshots/ios/en/workout.webp" width="200" alt="iPhone: workout with 3D figure"> | <img src="docs/screenshots/ios/en/progress.webp" width="200" alt="iPhone: Progress"> |
| **Android** | <img src="docs/screenshots/android/en/today.webp" width="200" alt="Android: Today"> | <img src="docs/screenshots/android/en/exercise.webp" width="200" alt="Android: exercise with 3D figure"> | <img src="docs/screenshots/android/en/workout.webp" width="200" alt="Android: workout with 3D figure"> | <img src="docs/screenshots/android/en/progress.webp" width="200" alt="Android: Progress"> |

On Android the 3D figure needs Android 13 with Vulkan 1.3; older devices show the 2D figure. The settings switch between male, female and 2D. The pictures below come from the Android app.

| Today | Workout | Progress |
|:---:|:---:|:---:|
| <img src="docs/screenshots/en/today.webp" width="260" alt="Today"> | <img src="docs/screenshots/en/workout.webp" width="260" alt="Workout"> | <img src="docs/screenshots/en/progress.webp" width="260" alt="Progress"> |

- **Today** shows the one workout that is next, with all exercises, repetitions and weights. Below, each goal tells how far you are and when the next milestone comes.
- **Workout** guides you set by set. The figure shows the movement, and the working muscles light up in red and orange. Afterwards you enter how many you did, and the next session adapts.
- **Progress** sums up sessions, load, goals and sets per muscle, and compares your week with the WHO recommendation.

| See and hear an exercise | Mistakes and hints | Look up a source |
|:---:|:---:|:---:|
| <img src="docs/screenshots/en/exercise.webp" width="260" alt="See and hear an exercise"> | <img src="docs/screenshots/en/mistakes.webp" width="260" alt="Mistakes and hints"> | <img src="docs/screenshots/en/source.webp" width="260" alt="Look up a source"> |

- **Search by body part:** tap a muscle of the figure and the list shows the exercises for it. Regions such as back or legs, and everything your plan leaves out, are filters below it.
- **Read aloud:** listen to a whole exercise or start at any section, automatically on opening if you like. The section being read is highlighted.
- **Explanation:** how to do it, breathing, common mistakes, and one hint each for beginners and for advanced users.
- **Research:** every statement names its study. Tap it to see the result, a link to the study and all exercises it applies to.

| Plans | Equipment | Badges |
|:---:|:---:|:---:|
| <img src="docs/screenshots/en/plans.webp" width="260" alt="Plans"> | <img src="docs/screenshots/en/equipment.webp" width="260" alt="Equipment"> | <img src="docs/screenshots/en/badges.webp" width="260" alt="Badges"> |

- **Plans:** 20 ready-made plans from 10-minute abs to barbell training. For a plan of your own UniFit makes a suggestion based on areas, goals, time and equipment, or you put it together yourself. The overview shows start, current state and goal of every exercise. If a body part is missing, UniFit suggests exercises for it.
- **Starting point:** UniFit uses what you did lately or what you enter. Otherwise the first set measures it: with body weight until shortly before the end, with weights through “Easy”, “Good” or “Hard”. Whoever wants fixed numbers switches the adjusting off.
- **Equipment:** enter what you have at home. UniFit only suggests weights you can really put together.
- **Badges** reward consistency. Points are limited per day, so training too much gives no advantage.

## Architecture

```
UniFit.Maui            → app head: DI, shell, styles, platform code
UniFit.Maui.Views      → pages (XAML), converters, {loc:Translate}
UniFit.Maui.Controls   → custom controls with [BindableProperty], figure and renderer
UniFit.Maui.Figure3D   → 3D figure with Stride, Windows, Android and iOS (preview)
UniFit.Maui.Services   → platform services (timer, notifications, speech)
UniFit.ViewModels      → state and commands, no logic
UniFit.Services        → training logic, workout flow, texts, settings
UniFit.Data            → LiteDB and built-in content (JSON)
UniFit.Motion          → motion data and skeleton in 3D, no UI dependency
UniFit.Models          → domain models
AgredoApplication.SportScience → sport science formulas, reusable, no dependencies
UniFit.Tests           → xUnit v3
```

Package versions are kept in one place, `Directory.Build.props`.

## Build and test

```bash
dotnet workload install maui
dotnet test --project UniFit.Tests/UniFit.Tests.csproj
dotnet run --project UniFit.Maui/UniFit.Maui.csproj -f net11.0-windows10.0.26100.0 -p:BundleWindowsRuntime=true
dotnet build UniFit.Maui/UniFit.Maui.csproj -f net11.0-android -t:Run
```

For a signed Android APK, put the keystore at `UniFit.Maui/unifit.keystore` (alias `unifit`) and run `pwsh -File scripts/build-android.ps1` with `UNIFIT_KEYSTORE_PASSWORD` set. The script writes `dist/UniFit-<version>-android.apk`.

## The figure

`animations.json` describes every exercise in metres and in 3D: pelvis, spine and the targets of hands and feet. `PoseSolver` works out elbows and knees.

```
MotionClip → ClipSampler → PoseSolver → SkeletonPose (3D) → IFigureRenderer → View
```

Only `IFigureRenderer` knows a graphics engine. Another one takes two steps:

1. Implement `IFigureRenderer` and `IFigureRendererFactory` with the new engine. `FigureFrame` provides joints, orientation of the body parts, muscles and camera.
2. Register the factory, as `UseFigure3D` does.

Exercises, pages and view models stay as they are.

### The 3D figure

On Windows, Android and iOS, the exercise and workout pages show a 3D figure, drawn by Stride 4.6 inside MAUI. It is a preview with nightly packages, details are in `UniFit.Maui.Figure3D/README.md`. Lists and the Mac keep the 2D figure. The settings offer male, female and 2D. Drag sideways to turn the figure, up or down scrolls the page. It needs Android 13 with Vulkan 1.3, or iOS 18. Other devices show 2D, and the settings say why.

```
MotionClip → PoseSolver → SkeletonPose → FigureRig    → bones of the figure
                                       → EquipmentRig → weights, bench, bar, wall
```

The models are in `assets/figure` and do not depend on Stride:

- **`unifit-figure-male.glb`, `unifit-figure-female.glb`:** Both share the same skeleton, so every exercise fits both. Bones are named like the values of `Segment`, plus two for the fingers of each hand, and are not nested. Muscles are separate materials, named like the values of `Muscle`. To light one up, swap its material.
- **`unifit-equipment.glb`:** dumbbell, barbell, curl bar, kettlebell, bench, box, pull-up bar, wall and floor, one node each.
- **Axes and units** are those of `UniFit.Motion`: metres, x = where the figure looks, y = up, z = its right side.

The models are generated, not drawn, and fall under the licence of this repository. To change them, edit `sculpt.py` or `equipment.py` and run:

```
pip install -r tools/figure3d/requirements.txt
python tools/figure3d/build.py
```

Nothing may pass through anything else in an exercise. `ClearanceTests` checks that with simple shapes. For a new clip, `python tools/figure3d/clearance.py <id>` measures both full figures to the millimetre, and `loosen.py <id>` moves the key poses as little as possible until everything is clear. It only knows distances, so check the technique afterwards. `"lift"` in a key lets hands, ankles, pelvis or spine take a detour on the way to the next one, for example a barbell past the knees.

## Training logic

A plan names exercises and rounds. `WorkoutPlanner` turns them into numbers for this person, in this order:

1. A **goal** for the exercise sets the repetitions or the weight.
2. The **history** of the last six weeks: when a workout goes well, the next one asks for a little more, otherwise not (`RepProgression`, `LoadProgression`).
3. What the user **entered**, as long as nothing was trained since then.
4. Otherwise the first set **measures** it: without a weight until about two repetitions before the end, with a weight through “Easy”, “Good” or “Hard”. `WorkoutRunner` fits the remaining sets right away.

Plans with fixed numbers (“Follow what I can do” is off) use exactly what they say. Yoga always keeps its times.

The rules for goals live in `ProgressionService`.

| | Steady | Fast |
|---|---|---|
| Build day | 60% of your maximum | 70% |
| Day after | 1 set at 40% | 2 sets at 50% |
| New test | after 6 build days | after 4 build days |

- If you manage fewer than 5 clean repetitions, you train an easier variation first.
- Goals with a weight, such as “10 lunges with 2 × 15 kg”, follow `WeightProgressionService`: a session every other day, more repetitions first, then the next weight you own. The goal counts as reached with one full set at the target weight. For one-sided exercises the weaker side counts.
- The plan says how many sets a build day has.
- Older goals that are “spread over the day” keep running. For them the total of the day counts.
- The percentages are careful rules of thumb and do not come from studies. The studies behind the principles are in `sources.json` and in the app under “Science”.

## Weights

| Class | Job |
|---|---|
| `PlateCalculator` (SportScience) | finds all weights that can be loaded evenly |
| `Inventory` | which weights and exercises the equipment allows |
| `LoadProgression` | more repetitions first, then the next weight you own |
| `WorkoutStarter` | sets weight and repetitions from the last session |
| `WeightRig` (Motion) | puts the weights into the hands of the figure |

- If the step to the next weight is larger than 20%, UniFit asks for more repetitions first. That is a rule of its own, not from a study.
- Barbell squats and bench presses require a rack.

## First start and tutorials

All three frameworks can be used in other apps as well:

- [AgredoApplication.Maui.Onboarding](https://github.com/Agredo/AgredoApplication.Maui.Onboarding): the questions of the first start
- [AgredoApplication.Maui.Tutorial](https://github.com/Agredo/AgredoApplication.Maui.Tutorial): the tour, tips at the right moment and the first steps
- [AgredoApplication.Maui.WhatsNew](https://github.com/Agredo/AgredoApplication.Maui.WhatsNew): the dialog that shows what is new after an update

What UniFit does with them is in `UniFit.Services/Guidance`:

| Class | Job |
|---|---|
| `WelcomeFlow` | the questions |
| `StarterPlans` | suggests plans that fit the answers and the equipment |
| `WelcomeService` | sets the app up with the answers; leaves people alone who already train |
| `UniFitTutorials` | tour, tips and first steps |
| `GuidanceEvents` | what the app reports to the tutorials |
| `whats-new.json` | the release notes; a test fails if the version of the app has none |

`GuidanceSetup` in the app project gives them the look of UniFit.

## Explanations and reading aloud

`GuidePresenter` builds the sections of an exercise from `exercises.json`, `guides.json` and `facts.json`. The same sections are shown and read aloud.

- `GuideReader` reads section by section and can start by itself.
- `ISpeechOutput` is the only place that knows a voice. A speech model of your own needs one new implementation and one line in `MauiProgram`.
- Every statement in `facts.json` names a study from `sources.json`. The tests check that.

## Your own plans

- `PlanSuggestionService` builds a plan from up to three areas, goals, level, days, minutes and equipment. Goals come first in every workout. With enough days each area gets workouts of its own, otherwise they share each one. From four strength days on, upper and lower body alternate.
- `PlanGapService` finds muscles that a plan leaves out, and as few exercises for them as possible with the equipment at hand. Back, chest, legs and core need an exercise of their own, for the other regions helping along counts as well.
- `WorkoutTimeEstimator` estimates the duration from the pace of the animation, 10 seconds to get ready per set and the breaks. After three complete workouts the estimate follows the measured times. The numbers are our own assumptions.
- `PlanEditorService` holds the draft. Built-in plans are copied when edited.
- `PlanFlow` asks the questions around creating, starting and ending, so that no progress gets lost by accident.
- Your own plans are stored as `UserPlan` in LiteDB and run on the same code as the built-in ones.

## Profile, statistics and badges

- All details under “About me” are optional. `AgredoApplication.SportScience` calculates with what is there and names what is missing. The package does not know UniFit, see its [README](AgredoApplication.SportScience/README.md) (German).
- `ExerciseEffort` contains two decisions of our own that do not come from studies: which MET value applies to which kind of exercise, and which number stands behind “Easy”, “Just right” and “Very hard”.
- Points and badges are calculated from the training history every time. Only the history is stored.
- Streaks count weeks with the weekly target reached. Rest days do not break them.

## Reminders

`ReminderService` schedules up to 60 notifications ahead. It reschedules when the start page opens and after every workout, so there is no reminder when everything is done for the day.

| Platform | `INotificationScheduler` uses | Limits |
|---|---|---|
| Android | `AlarmManager`, survives restarts and time changes | may be a few minutes late |
| iOS, Mac | `UNUserNotificationCenter` | at most 64 scheduled per app |
| Windows | scheduled toasts | none known |

If the app is not opened for a long time, reminders end once the scheduled ones are used up.

## Automatic checks

- `build.yml`: tests plus builds for Android and Windows. iOS and Mac are only compiled, because the GitHub machines do not always have the right Xcode.
- `smoke.yml`: starts the app in an Android emulator, walks through it and keeps screenshots. On Windows, `windows.ps1` operates the app through its accessibility interface.
- `screenshots.py` takes the pictures of the READMEs. Start `smoke.yml` by hand with the option “screenshots”. The app records the example data itself.
- `android-release.yml` (workflow **Release**): builds the signed Android APK and the signed Windows MSIX bundle (`x64` + `arm64`, with `.msixupload` and `.cer`) and attaches them to a GitHub Release when a tag such as `v0.1.4` is pushed, or when started by hand. The secrets are `UNIFIT_KEYSTORE_BASE64`, `UNIFIT_KEYSTORE_PASSWORD`, `WINDOWS_CERTIFICATE_BASE64` and `WINDOWS_CERTIFICATE_PASSWORD`.

## Extending the content

| What | File in `UniFit.Data/Content` |
|---|---|
| Exercise | `exercises.json` and a clip with the same id in `animations.json` |
| Mistakes and hints | `guides.json` |
| Research finding | `facts.json`, with the id of the source |
| Plan | `plans.json` |
| Source | `sources.json` |

An exercise with weights also needs `load` and, if required, `needs` in `exercises.json`, and `held` in `animations.json`.

**New language:** add `Strings.<code>.resx`, add the code to `LocalizationService.SupportedLanguages` and to the language selection, and add the texts to the JSON files.

## Privacy

UniFit does not fetch anything from the internet; links to studies open the browser. The only exception is the store, if somebody wants to support UniFit (see Support). The switch “Online features” is prepared for a later food search and is off by default. Every online feature must check `IAppSettings.OnlineAccess`.

**Backup:** The settings save everything to one JSON file and restore it on the same or another device, on any system. Restoring replaces the existing data, all of it or nothing. The file is not encrypted. New kinds of data belong in `BackupContent`, a test watches over that.

**Syncing devices:** Two devices in the same network exchange their data directly, encrypted and without a server ([AgredoApplication.Maui.Nearby](https://github.com/Agredo/AgredoApplication.Maui.Nearby)). They are only visible while the page “Sync devices” is open, and are paired once by comparing a number.

- **Merge:** Afterwards both have everything of both. If the same thing was changed on both, the newer change counts. Deleted things stay deleted, unless the other device changed them later. Only one plan can run; the one with more completed workouts stays.
- **Replace:** One device gets exactly what the other has. The rest stays as it is.
- Before syncing you choose what belongs to it: everything, or only workouts, goals, plans, profile and weight, equipment, reminders or settings.
- The other device has to agree to every sync, because a friend's phone can be paired as well.
- A restored backup counts as old: when merging, whatever was changed or deleted on the other device wins.

**Sharing:** Own plans and the equipment can be passed on one by one, as a file or directly to a device nearby. The receiver only gets what is not there yet, nothing is replaced. A file is added with the file icon at the top of Plans or Equipment.

The rules are in `SyncMerger` and `SharingService`. New kinds of data need an entry in `PartOf` there, a test watches over that. `LiteDbRepository` remembers the time of every change by itself.

## UniTracks

If you also use [UniTracks](https://github.com/Agredo/UniTracks), our workout and activity tracker, on the same device, your UniFit workouts can count there as points. When UniTracks is installed, the switch “Points for UniTracks” appears in the settings; it is off by default. UniTracks has to be version 0.6.1 or newer and opened at least once.

- With the switch on, UniFit passes on finished workouts so they earn coins and XP in UniTracks, including the ones already done. Only date, duration and a random id are shared; no exercises, weights or body data.
- Everything stays on the device through [AgredoApplication.Maui.AppBridge](https://github.com/Agredo/AgredoApplication.Maui.AppBridge). On iPhone and iPad both apps use the App Group `group.com.agredoapplication.shared`, on Android a content provider that only answers apps with the same signing key, and on Windows a shared folder of the same publisher. Nothing goes to the internet.
- Switching it off deletes UniFit's list. What UniTracks has already counted stays there until it is deleted in UniTracks.

The implementation is in `UniTracksLink`; the privacy text is in [docs/privacy-policy.md](docs/privacy-policy.md).

## Support

All features are free for everybody. Whoever likes can support UniFit in the settings, once (small, medium, large) or as a subscription (monthly, yearly). The thank-you is a badge in the profile and a golden figure, which can be switched off.

- **Stores:** `SupportStore` sells through the App Store (iPhone, iPad, Mac) and the Microsoft Store, with [Plugin.InAppBilling](https://github.com/jamesmontemagno/InAppBillingPlugin). There is no store on Android yet, so the page is hidden there.
- **Products:** `SupportProduct.All`. The ids are the ones in Partner Center; in App Store Connect, `com.agredoapplication.unifit.` comes in front.
- **Memory:** The stores do not remember one-time support. `SupportMemory` keeps it on the device, and it is part of backups and of syncing the settings. A subscription counts until the end of the paid period, plus seven days for devices that were offline.
- **Contact with the store:** when the support page is opened, and at the start of the app only if a paid period has ended or a purchase waits for approval.
- **Trying it out:** A debug build for Windows that did not come from a package uses a simulated store. Nothing is paid there. On Apple devices, use a sandbox account.

## Note

UniFit does not replace medical or therapeutic advice.

## License

[MIT](LICENSE)

The app lists the licences of everything it contains under Settings → Licences. The list is `licenses.json`, made by `tools/licenses`:

1. On Windows, Linux and a Mac: restore the app, then run `python tools/licenses/collect.py raw-<system>.json`.
2. Run `python tools/licenses/build.py raw-*.json`. It stops at packages that are not in `entries.json` yet.

A test fails if a project uses a package that is not in the list.
