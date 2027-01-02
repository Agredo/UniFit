# UniFit bauen – Windows MSIX für den Microsoft Store

Wie aus dem aktuellen Stand von `main` ein Store-fähiges MSIX-Bundle (x64 + arm64) entsteht.
Vorbilder sind **Penban** (`docs/store-release.md`, `scripts/build-release.ps1`,
`Penban.Maui.csproj`), **Nexile** (`BUILD.md`) und **UniTracks** (`PACKAGING.md`).

Aktueller Stand im Code: **UniFit 0.1.5** (Build 12), Windows-Paketversion **0.1.5.0**.

Seit 0.1.1 ist das Bundle deutlich kleiner: **117,9 MB statt 208,3 MB (−43 %)** – Details unter
[Paketgröße reduzieren](#paketgröße-reduzieren-011).

## Ergebnis in `dist\`

```powershell
pwsh -File scripts\build-release.ps1
```

Erzeugt in `C:\Projects\UniFit\dist\`:

| Datei | Zweck |
| --- | --- |
| `UniFit.Maui_0.1.5.0_x64_arm64.msixbundle` | Bundle mit x64- und arm64-Paket, zum Sideloaden/Testen |
| `UniFit.Maui_0.1.5.0_x64_arm64_bundle.msixupload` | Upload-Datei für Partner Center / `msstore` (enthält das Bundle) |
| `UniFit.Maui_0.1.5.0_x64_arm64.cer` | Zertifikat zur Prüfung/Installation der Signatur |

`dist\` ist per `.gitignore` ausgeschlossen. Ältere `UniFit*`-Dateien werden beim nächsten
Lauf entfernt, sofern nicht `-KeepOldArtifacts` gesetzt ist.

Stand des letzten Builds (0.1.4), lokal signiert gebaut. Größer als die 117,9 MB weiter unten,
weil inzwischen die 3D-Figur mit Stride enthalten ist:

| Datei | Größe | SHA-256 |
| --- | --- | --- |
| `UniFit.Maui_0.1.4.0_x64_arm64.msixbundle` | 183.708.793 Bytes | `4EF68ACE6B01D5BEDB19A90B51C8C398B699ACC255A476172D526A174CC8812C` |
| `UniFit.Maui_0.1.4.0_x64_arm64_bundle.msixupload` | 183.681.059 Bytes | `99C33500DC814065A97E4E4E7F7DEA42DBCBBDA83EF3B7DA9B612D69D5C60D7D` |

## Voraussetzungen (einmalig)

| Tool | Stand | Hinweis |
| --- | --- | --- |
| .NET SDK | `11.0.100` (`global.json`, rollForward `latestFeature`) | `dotnet --version` |
| Workload | `maui-windows` | `dotnet workload install maui-windows` |
| PowerShell | 7+ (`pwsh`) | |
| Windows SDK Build Tools | automatisch via NuGet | |
| Signaturzertifikat | Thumbprint `727E15C7BE0E2740F464383F1D81FE6314C1F357` | liegt in `Cert:\CurrentUser\My`, Subject `CN=B267D9E1-E6F1-4B60-B1C1-BFA75BF2BF2B`, gültig bis 18.08.2029 |

Fehlt das Zertifikat auf einem Rechner, lässt das Skript die Signatur automatisch weg
(`-p:AppxPackageSigningEnabled=false`) und baut trotzdem ein Store-fähiges Paket – Partner Center
signiert neu. Sideloaden ist dann ohne eigenes Zertifikat nicht möglich.

## Versionsnummern

Drei Stellen müssen zusammenpassen, sonst bricht `scripts\build-release.ps1` ab:

| Stelle | Datei | Wert |
| --- | --- | --- |
| `ApplicationDisplayVersion` | `UniFit.Maui\UniFit.Maui.csproj` | `0.1.5` |
| `ApplicationVersion` | `UniFit.Maui\UniFit.Maui.csproj` | `12` (Android-`versionCode` und Buildnummer bei TestFlight, nicht die Store-Paketversion) |
| `Identity Version` | `UniFit.Maui\Platforms\Windows\Package.appxmanifest` | `0.1.5.0` |

- Die vierte Stelle gehört dem Store und bleibt `0`. Die MSIX-Werkzeuge übernehmen die Version
  **nicht** aus `ApplicationDisplayVersion`, sondern lesen `Identity Version` wörtlich aus dem
  Manifest.
- Der Store nimmt eine Paketversion nur einmal an. Vor einer neuen Einreichung alle Stellen
  gemeinsam anheben (z. B. `0.1.5` → `0.1.5.0`). Zu jeder Version gehören Neuigkeiten in
  `UniFit.Services\Guidance\whats-new.json`, sonst schlägt ein Test fehl.
- Eine abgelehnte Einreichung verbraucht die Version ebenfalls.

## Store-Identität

In `UniFit.Maui\Platforms\Windows\Package.appxmanifest` steht die Identität aus dem
Agredo-Schema (wie Penban, Nexile, UniTracks):

| Feld | Wert |
| --- | --- |
| Package Identity Name | `21006AgredoApplication.UniFit` |
| Publisher | `CN=B267D9E1-E6F1-4B60-B1C1-BFA75BF2BF2B` |
| PublisherDisplayName | `Agredo Application` |
| ApplicationId (Android/iOS) | `com.agredoapplication.unifit` (unverändert) |

Der Manifest-`Publisher` muss exakt dem Zertifikatssubject entsprechen, sonst scheitert die
MSIX-Signatur mit `0x8007000B`. Partner Center vergleicht Name, Publisher und
PublisherDisplayName **case-sensitiv** mit dem Produkt. Sobald das UniFit-Produkt im Partner Center
angelegt ist, die Werte unter *Produktverwaltung → App-Identitätsdetails* abgleichen und bei
Abweichung Manifest (und ggf. Zertifikat) anpassen.

## Was für den MSIX-Build konfiguriert ist

### `UniFit.Maui.csproj`

- Standard bleibt unverpackt: `WindowsPackageType=None`, damit Debuggen/F5 normal läuft.
- Opt-in über `-p:UniFitMsix=true`:
  - `WindowsPackageType=MSIX`, `EnableMsixTooling=true`, `GenerateAppxPackageOnBuild=true`,
    `AppxBundle=Always`
  - `UapAppxPackageBuildMode=StoreAndSideload` → schreibt `.msixbundle` **und** `.msixupload`
  - `AppxSymbolPackageEnabled=false` → die Symbol-Erzeugung scheitert sonst am dotnet-CLI, weil
    `mspdbcmf.exe` aus Visual Studio nicht aufgelöst wird (Penban-Lektion); Partner Center braucht
    keine Symbole
  - `AppxBundleAutoResourcePackageQualifiers=Scale|DXFeatureLevel` → behält die deutschen
    Satellitenassemblys (`de\UniFit.Services.resources.dll`) im Paket, statt sie still zu verlieren
    (WindowsAppSDK#5869)
  - `SelfContained=true` → die .NET-Runtime steckt im Paket. Damit gibt es keine nicht deklarierte
    Laufzeitabhängigkeit (Store-Policy 10.2.4).
  - `WindowsAppSDKSelfContained=false` → das Windows App SDK kommt aus dem Framework-Paket
    `Microsoft.WindowsAppRuntime.2` (MinVersion `2.5.1.0`), das als `PackageDependency` im Manifest
    steht und vom Store automatisch mitinstalliert wird. Das spart pro Architektur rund 30 MB
    WinUI/AI/ML-Binaries.
  - `SatelliteResourceLanguages=en;de` → nur die tatsächlich unterstützten Sprachen; die übrigen
    ~90 Sprachressourcen entfallen.
  - Signatur mit `PackageCertificateThumbprint=727E15C7BE0E2740F464383F1D81FE6314C1F357`

### `Directory.Build.props`

- `-p:Platform=<x64|arm64>` wird für Windows-TFMs in
  `RuntimeIdentifier=win-<Platform>` und `PlatformTarget=<Platform>` übersetzt.
  Ohne diese Zuordnung fällt das MAUI-SDK auf die Host-Architektur zurück; der verschachtelte
  Bundle-Build erbt dann die falsche RID – das arm64-Paket enthält einen x64-App-Host und startet
  nicht (genau dieser Fehler passierte bei Penban 0.5.0).
- Bei `UniFitMsix=true` werden `RuntimeIdentifiers=win-x64;win-arm64` gesetzt, damit der
  verschachtelte Bundle-Build (der nur `Platform` übergibt und nie restored) nicht mit
  `NETSDK1047` abbricht.

### `Directory.Build.targets`

- Architecture Guard (`UniFitValidateWindowsArchitecture`, Fehlercode `UNIFIT0001`): prüft vor dem
  Start, dass `UniFit.Maui.exe`, `Microsoft.WindowsAppRuntime.Bootstrap.dll` und
  `UniFit.Maui.dll` zur Zielplattform passen. Ein gemischtes Paket würde sonst installieren und
  erst beim Start mit `FileLoadException` sterben. Abschaltbar mit
  `-p:UniFitSkipWindowsArchitectureCheck=true`.
- `UniFitRemoveRedundantWindowsMLNativeFiles`: entfernt beim framework-abhängigen Windows App SDK
  die nativen ML-DLLs (`onnxruntime.dll`, `DirectML.dll`, `Microsoft.Windows.AI.MachineLearning.dll`)
  aus dem App-Payload, die das NuGet-Paket `Microsoft.Windows.AI.MachineLearning` trotzdem
  beisteuert. Sie liegen bereits im Framework-Paket `Microsoft.WindowsAppRuntime.2`.

## Paketgröße reduzieren (0.1.1)

Vorher (0.1.0, self-contained Windows App SDK): 208,3 MB Bundle, 105,6 MB x64 / 107,6 MB arm64.
Nachher (0.1.1): **117,9 MB Bundle, 62,8 MB x64 / 60,8 MB arm64**.

Was die Größe reduziert hat:

| Maßnahme | Wirkung |
| --- | --- |
| Windows App SDK framework-abhängig (`WindowsAppSDKSelfContained=false`) | WinUI, DWrite, AI/Search/Widgets-Komponenten kommen aus dem Framework-Paket statt doppelt ins Bundle (~30 MB pro Architektur) |
| Doppelte native Windows-ML-DLLs aus dem App-Payload entfernt | ~17 MB komprimiert pro Architektur weniger |
| `PublishReadyToRun=false` (bereits gesetzt) | keine vorkompilierten Native-Images |
| `SatelliteResourceLanguages=en;de` | nur noch `de` als Satellitenordner im Paket |

Warum ONNX/DirectML überhaupt im Paket waren: UniFit verwendet kein ONNX. Die DLLs kamen
transitiv über `Microsoft.WindowsAppSDK 2.5.1` → `Microsoft.WindowsAppSDK.ML` →
`Microsoft.Windows.AI.MachineLearning` (von MAUI hereingezogen) und wurden beim self-contained
Windows App SDK automatisch mitkopiert. In 0.1.1 sind die großen nativen ML-DLLs weder im
x64- noch im arm64-Paket; übrig bleiben nur kleine verwaltete Projektionen
(`Microsoft.ML.OnnxRuntime.dll`, `Microsoft.Windows.AI.MachineLearning.Projection.dll`,
`Microsoft.Windows.Search.Projection.dll`, `Microsoft.Windows.Widgets.Projection.dll`, zusammen
~0,65 MB), die nicht aufgerufen werden.

Was bewusst **nicht** reduziert wurde:

- `.NET` bleibt self-contained (Store-Policy 10.2.4, sonst müsste die .NET-Abhängigkeit in den
  ersten Zeilen der Store-Beschreibung genannt werden).
- Kein Trimming (`PublishTrimmed`) – WinUI/XAML ist nicht trim-sicher.
- SkiaSharp (`libSkiaSharp.dll`, ANGLE `libGLESv2.dll`/`libEGL.dll`) und
  `Microsoft.Windows.SDK.NET.dll` bleiben, weil die Figuren-/XAML-Oberfläche sie braucht.

## Build-Ablauf (was das Skript macht)

`scripts\build-release.ps1` läuft im Repo-Wurzelverzeichnis (dort greift `global.json`), nutzt ein
temporäres `AppxPackageDir` und baut nacheinander:

```powershell
# 1) x64
dotnet build UniFit.Maui\UniFit.Maui.csproj -f net11.0-windows10.0.26100.0 -c Release `
  -p:UniFitMsix=true -p:Platform=x64 -p:AppxPackageDir=<temp>\

# 2) arm64
dotnet build UniFit.Maui\UniFit.Maui.csproj -f net11.0-windows10.0.26100.0 -c Release `
  -p:UniFitMsix=true -p:Platform=arm64 -p:AppxPackageDir=<temp>\

# 3) Bundle x64+arm64 (der letzte Eintrag in AppxBundlePlatforms ist die Plattform des Laufs)
dotnet build UniFit.Maui\UniFit.Maui.csproj -f net11.0-windows10.0.26100.0 -c Release `
  -p:UniFitMsix=true -p:Platform=arm64 -p:AppxBundlePlatforms="x64|arm64" -p:AppxPackageDir=<temp>\
```

Danach kopiert das Skript die Artefakte nach `dist\` und räumt das Temp-Verzeichnis weg.

Wichtig:

- **Nur `-p:Platform` setzen**, nicht zusätzlich `-p:PlatformTarget` oder `-p:RuntimeIdentifier` –
  sonst passen RID und Architektur im verschachtelten Bundle-Build nicht zusammen.
- Windows- und Android-Builds **nie parallel** starten: Sie restaurieren dieselben
  Bibliotheksprojekte; ein Android-Restore kann `project.assets.json` ohne Windows-RIDs
  überschreiben (`NETSDK1047`).
- Der Bundle-Lauf baut die fehlende Architektur selbst verschachtelt mit; die Einzelläufe davor
  sichern Restore und Paketierung ab.
- Logs landen unter `%TEMP%\unifit-msix-*.log`.
- `-ExtraArguments` wird an jeden `dotnet build`-Aufruf angehängt. Auf GitHub bleibt damit
  `-p:MauiTargetFrameworks=net11.0-windows10.0.26100.0` gesetzt, sodass der Runner nur die
  Windows-Workload braucht.

## GitHub Actions: Release-Workflow (APK + MSIX)

Der Workflow **Release** (`.github\workflows\android-release.yml`) baut bei einem Tag `v*` oder
per „Run workflow“ beide Pakete signiert und hängt sie an das GitHub-Release:

| Job | Ergebnis |
| --- | --- |
| `android` | `UniFit-<Version>-android.apk` |
| `windows` | `UniFit.Maui_<Version>.0_x64_arm64.msixbundle`, `…_bundle.msixupload`, `…_x64_arm64.cer` |
| `publish` | lädt alle Dateien aus `dist\` an das Release `v<Version>` |

Der Windows-Job braucht nur `maui-windows` und ruft das Skript so auf:

```powershell
./scripts/build-release.ps1 -ExtraArguments '-p:MauiTargetFrameworks=net11.0-windows10.0.26100.0'
```

Zuvor importiert er das Signaturzertifikat als PFX aus den Repository-Secrets nach
`Cert:\CurrentUser\My`; das Skript signiert dann automatisch. Nach dem Build prüft der Workflow die
MSIX-Signatur über den erwarteten Zertifikats-Thumbprint
`727E15C7BE0E2740F464383F1D81FE6314C1F357` (auf dem Runner ist die selbstsignierte Kette nicht
vertrauenswürdig, deshalb Thumbprint statt `Status -eq Valid`).

Benötigte Repository-Secrets (Settings → Secrets and variables → Actions):

| Secret | Inhalt |
| --- | --- |
| `UNIFIT_KEYSTORE_BASE64` | Android-Keystore (`unifit.keystore`) als Base64 |
| `UNIFIT_KEYSTORE_PASSWORD` | Passwort des Android-Keystores |
| `WINDOWS_CERTIFICATE_BASE64` | Windows-Signaturzertifikat (`.pfx` mit privatem Schlüssel) als Base64 |
| `WINDOWS_CERTIFICATE_PASSWORD` | Passwort des PFX |

Lokal lautet der Befehl für das Bundle weiterhin `pwsh -File scripts\build-release.ps1`; fehlt das
Zertifikat im Zertifikatspeicher, wird unsigniert gebaut (für den Store ausreichend, Partner Center
signiert neu).

## Verifikation des Ergebnisses

Geprüft am gebauten 0.1.1.0-Bundle:

- `.msixbundle` enthält `UniFit.Maui_0.1.1.0_arm64.msix` (60,8 MB) und
  `UniFit.Maui_0.1.1.0_x64.msix` (62,8 MB).
- Beide Manifeste: `Identity Name=21006AgredoApplication.UniFit`,
  `Publisher=CN=B267D9E1-E6F1-4B60-B1C1-BFA75BF2BF2B`, `Version=0.1.1.0`,
  `ProcessorArchitecture` = `x64` bzw. `arm64`; `PackageDependency`
  `Microsoft.WindowsAppRuntime.2` MinVersion `2.5.1.0`.
- x64-Paket: `UniFit.Maui.exe`, `Microsoft.WindowsAppRuntime.Bootstrap.dll`, `UniFit.Maui.dll`
  und `UniFit.Services.dll` sind `AMD64`; arm64-Paket: alles `ARM64`.
- `coreclr.dll` ist in beiden Paketen vorhanden (self-contained .NET), WinUI/`Microsoft.ui.xaml.dll`
  nicht (kommt aus dem Framework-Paket).
- Große ML-DLLs (`onnxruntime.dll`, `DirectML.dll`, `Microsoft.Windows.AI.MachineLearning.dll`)
  sind in beiden Paketen **nicht** enthalten.
- Deutsch liegt drin: `de/Microsoft.Maui.Controls.resources.dll` und
  `de/UniFit.Services.resources.dll`; `de` ist der einzige Sprachordner.
- Signatur des Bundles: `Valid`, Subject `CN=B267D9E1-E6F1-4B60-B1C1-BFA75BF2BF2B`,
  Thumbprint `727E15C7BE0E2740F464383F1D81FE6314C1F357`.
- `.msixupload` ist ein ZIP mit dem vollständigen `.msixbundle`.
- Installations-/Starttest auf Windows 11 ARM64: Bundle per `Add-AppxPackage` installiert
  (`21006AgredoApplication.UniFit_0.1.1.0_arm64__mer5cbnfpf0er`), App gestartet, Fenster
  „UniFit“ erschienen und `Responding=True`.

## Sideload-Installation (Test)

Zertifikat einmalig in `Vertrauenswürdige Personen` des lokalen Rechners legen (Admin-Shell):

```powershell
Import-Certificate -FilePath C:\Projects\UniFit\dist\UniFit.Maui_0.1.5.0_x64_arm64.cer `
  -CertStoreLocation Cert:\LocalMachine\TrustedPeople
```

Dann das Bundle installieren:

```powershell
Add-AppxPackage -Path C:\Projects\UniFit\dist\UniFit.Maui_0.1.5.0_x64_arm64.msixbundle
```

Die .NET-Runtime ist self-contained im Paket, das Windows App SDK nicht: Das Gerät braucht
`Microsoft.WindowsAppRuntime.2` ab `2.5.1.0` (im Store-Installationsfall wird die deklarierte
Abhängigkeit automatisch mitinstalliert). Für Sideload auf einem Rechner ohne Runtime das
Dependency-Paket passend zur Architektur installieren – im Build-Output liegt es unter
`<AppxPackageDir>\<Paket>_Test\Dependencies\<arch>\Microsoft.WindowsAppRuntime.2.msix`, oder
das Windows App Runtime-Redistributable installieren. Der Store liefert das Bundle mit beiden
Architekturen aus und installiert die passende.

## Upload in den Microsoft Store

1. **Produkt „UniFit“ im Partner Center anlegen** (und die einmalige Erstveröffentlichung
   zuerst von Hand machen – danach kann die CLI übernehmen). Paketname, Publisher und
   PublisherDisplayName abgleichen (siehe „Store-Identität“). Solange kein UniFit-Produkt
   existiert, gibt es auch keine Store-Produkt-ID.
2. **`.msixupload` hochladen** – das ist die dokumentierte Upload-Datei für Partner Center
   (`UniFit.Maui_0.1.5.0_x64_arm64_bundle.msixupload`). Ein nacktes `.msixbundle` wird ebenfalls
   akzeptiert, die `.msixupload` ist aber der übliche Weg.
3. **Version prüfen:** Die Paketversion muss größer sein als die zuletzt eingereichte. 0.1.5.0
   kann nur einmal eingereicht werden.
4. **Beschreibung / Store-Policy:** .NET bleibt self-contained, damit die Paketprüfung keine
   nicht mitgelieferte .NET-Laufzeit bemängelt (Policy 10.2.4, bei Penban 0.5.13 aufgefallen).
   Das Windows App SDK ist als `PackageDependency` `Microsoft.WindowsAppRuntime.2` deklariert –
   Framework-Abhängigkeiten dieser Art sind im Store erlaubt und werden mitinstalliert.
   Falls die Beschreibung Laufzeit-/Preisaussagen macht, die Penban-Regeln beachten
   (`docs\store-listing.md` dort) – „kostenlos“ nicht unqualifiziert über einem kostenpflichtigen
   Teil verwenden.
5. **Optional per CLI** (Vorbild `Penban\scripts\store-connect.ps1` und `store-publish.ps1`,
   Microsoft Store Developer CLI `msstore`):

   ```powershell
   winget install Microsoft.DotNet.DesktopRuntime.9
   winget install "Microsoft Store Developer CLI"
   msstore reconfigure --tenantId <tenant> --sellerId <seller> --clientId <client> --clientSecret <secret>
   msstore publish UniFit.Maui -i dist\UniFit.Maui_0.1.5.0_x64_arm64_bundle.msixupload -id <Store-Produkt-ID> --noCommit
   ```

   `msstore` lokal braucht eine Entra-App mit Rolle **Manager** im Partner Center; Zugangsdaten
   niemals ins Repository schreiben. Achtung: `msstore publish` legt den offenen Entwurf neu an –
   Metadaten danach bearbeiten. `--noCommit` ist kein Trockenlauf, der Upload belegt die Version.
6. Der Store signiert das Paket mit einem Microsoft-Zertifikat neu; das selbst-signierte
   Entwicklerzertifikat ist nur für Sideload/Tests relevant.

## Android-APK

Zum direkten Installieren, signiert wie bei Penban und UniTracks mit einem eigenen Schlüssel:

```powershell
pwsh -File scripts\build-android.ps1 -CreateKeystore   # nur beim allerersten Mal
pwsh -File scripts\build-android.ps1
```

- Ergebnis: `dist\UniFit-<Version>-android.apk` (arm64 und x86_64). Läuft auch auf dem Mac.
- Schlüssel: `UniFit.Maui\unifit.keystore`, Alias `unifit`, nur lokal. **Zusammen mit dem Passwort
  sichern**, denn Android verweigert das Update einer App, deren Schlüssel sich geändert hat.
- Das Passwort steht nicht in der `.csproj`, weil dieses Repo öffentlich ist. Das Skript fragt danach oder
  nimmt `UNIFIT_KEYSTORE_PASSWORD`.
- Windows- und Android-Build nacheinander laufen lassen, nie gleichzeitig.
- Auf GitHub baut derselbe Release-Workflow wie beim MSIX (`android-release.yml`, Workflow
  **Release**) das APK mit; der Keystore kommt aus `UNIFIT_KEYSTORE_BASE64` und
  `UNIFIT_KEYSTORE_PASSWORD`, siehe „GitHub Actions: Release-Workflow“.

## Gelernte Fallstricke (aus Penban/Nexile übernommen)

- **Architekturgebundene Agredo-Pakete:** `AgredoApplication.Maui.Tutorial/Onboarding 0.1.1`
  liefern architecturspezifische Windows-DLLs (Tutorial AMD64, Onboarding ARM64). Auf der
  jeweils anderen Architektur crasht die App beim Start mit `FileNotFoundException` /
  `0x8007000B` (`BadImageFormat`). 0.1.2 ist AnyCPU und wird verwendet; die Pins stehen in
  `Directory.Build.props`.
- **ONNX/DirectML sind nicht UniFit-Code:** Sie stammen transitiv aus dem Windows App SDK
  (`Microsoft.WindowsAppSDK.ML` / `Microsoft.Windows.AI.MachineLearning`). Framework-abhängiges
  Windows App SDK plus Entfernen der Duplikate (siehe oben) genügt; im App-Code gibt es keine
  ONNX-Nutzung (nur ein Kommentar in `ISpeechOutput.cs` als Idee).
- **Falsche Architektur im Bundle:** Nur `-p:Platform` setzen und den Guard aktiv lassen.
- **`NETSDK1047` im Bundle-Lauf:** Beide Windows-RIDs (`win-x64;win-arm64`) müssen beim Restore
  bekannt sein.
- **Fehlende Symbol-Tools (`MSB4044`):** `AppxSymbolPackageEnabled=false`.
- **Deutsche Texte fehlen im Paket:** `AppxBundleAutoResourcePackageQualifiers=Scale|DXFeatureLevel`.
- **`PRI263`-Warnungen** bei `WINAPPSDKGENERATEPROJECTPRIFILE` für die Satellitenassemblys sind
  bei diesem Setup bekannt; die `de`-Ressourcen sind im Paket enthalten (siehe Verifikation).
- **Zertifikat fehlt:** Das Skript baut unsigniert weiter; für Store-Upload ausreichend, für
  Sideload Zertifikat installieren oder auf einem Rechner mit Zertifikat bauen.
- **Sauberer Build bei Architekturwechsel:** Die Platform wandert in die Ausgabepfade
  (`bin\x64`, `bin\arm64`, `win-x64`, `win-arm64`), sodass sich die Architekturen nicht
  gegenseitig überschreiben. Bei merkwürdigen Fehlbildern `bin\`/`obj\` der betroffenen Projekte
  löschen und neu bauen.

## Referenzen

- `C:\Projects\Penban\docs\store-release.md` – Store-Einreichung, `msstore`, Versionen, Policy 10.2.4
- `C:\Projects\Penban\scripts\build-release.ps1` – Vorlage für das Release-Skript
- `C:\Projects\Penban\Penban\Penban.Maui\Penban.Maui.csproj` – kommentierte MSIX-Konfiguration
- `C:\Projects\Nexile\Nexile\BUILD.md` – MSIX-Einzelpakete und Zertifikatsinstallation
- `C:\Projects\UniTracks\PACKAGING.md` – Identitäten und Windows-MSIX-Vorgehen
