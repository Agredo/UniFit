#Requires -Version 7.0
<#
.SYNOPSIS
    Baut das signierte Android-APK von UniFit nach dist\. Laeuft unter Windows, macOS und Linux.

.DESCRIPTION
    Signiert wird mit UniFit.Maui\unifit.keystore (Alias unifit). Die Datei liegt nur lokal und ist per
    .gitignore ausgeschlossen. Das Passwort kommt aus UNIFIT_KEYSTORE_PASSWORD, sonst fragt das Skript.

.PARAMETER CreateKeystore
    Erzeugt den Keystore beim allerersten Mal. Ein vorhandener wird nie ueberschrieben: Android verweigert
    das Update einer App, deren Schluessel sich geaendert hat.

.EXAMPLE
    pwsh -File scripts\build-android.ps1 -CreateKeystore

.EXAMPLE
    pwsh -File scripts\build-android.ps1
#>
[CmdletBinding()]
param([switch]$CreateKeystore)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'UniFit.Maui/UniFit.Maui.csproj'
$keystore = Join-Path $repoRoot 'UniFit.Maui/unifit.keystore'
$dist = Join-Path $repoRoot 'dist'

if (-not $env:JAVA_HOME) {
    $jdk = Get-ChildItem 'C:\Program Files (x86)\Android\openjdk', 'C:\Program Files\Android\openjdk', '/Library/Java/JavaVirtualMachines' -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name | Select-Object -Last 1
    if (-not $jdk) { throw 'JAVA_HOME ist nicht gesetzt und es wurde kein JDK gefunden.' }
    $env:JAVA_HOME = if ($IsMacOS) { Join-Path $jdk.FullName 'Contents/Home' } else { $jdk.FullName }
}

if ($CreateKeystore -and (Test-Path $keystore)) { throw "Es gibt schon einen Keystore: $keystore" }
if (-not $CreateKeystore -and -not (Test-Path $keystore)) {
    throw "Keystore fehlt: $keystore`nBackup einspielen. Nur wenn es noch nie einen gab: -CreateKeystore."
}

$ownPassword = -not $env:UNIFIT_KEYSTORE_PASSWORD
try {
    if ($ownPassword) {
        $env:UNIFIT_KEYSTORE_PASSWORD = Read-Host 'Passwort des Keystores' -MaskInput
        if ($CreateKeystore -and (Read-Host 'Passwort wiederholen' -MaskInput) -cne $env:UNIFIT_KEYSTORE_PASSWORD) {
            throw 'Die Passwoerter sind verschieden.'
        }
    }

    if ($CreateKeystore) {
        & (Join-Path $env:JAVA_HOME 'bin/keytool') -genkeypair -keystore $keystore -storetype PKCS12 -alias unifit `
            -keyalg RSA -keysize 2048 -validity 10000 -dname 'CN=Agredo Application' -storepass:env UNIFIT_KEYSTORE_PASSWORD
        if ($LASTEXITCODE -ne 0) { throw 'Der Keystore wurde nicht erzeugt.' }
        Write-Host "Neu: $keystore - jetzt sichern, zusammen mit dem Passwort." -ForegroundColor Yellow
    }

    # The SDK is pinned by global.json, which dotnet looks for from the current folder.
    Push-Location $repoRoot
    try {
        dotnet publish $project -f net11.0-android -c Release -p:AndroidPackageFormat=apk -p:MauiTargetFrameworks=net11.0-android
        if ($LASTEXITCODE -ne 0) { throw 'Der Build ist fehlgeschlagen.' }
    }
    finally { Pop-Location }
}
finally {
    if ($ownPassword) { $env:UNIFIT_KEYSTORE_PASSWORD = $null }
}

$version = [regex]::Match((Get-Content $project -Raw), '<ApplicationDisplayVersion>([^<]+)<').Groups[1].Value
$signed = Join-Path $repoRoot 'UniFit.Maui/bin/Release/net11.0-android/publish/com.agredoapplication.unifit-Signed.apk'
$target = Join-Path $dist "UniFit-$version-android.apk"
New-Item -ItemType Directory -Path $dist -Force | Out-Null
Copy-Item $signed $target -Force
Write-Host ("{0} ({1:0.0} MB)" -f $target, ((Get-Item $target).Length / 1MB)) -ForegroundColor Green
