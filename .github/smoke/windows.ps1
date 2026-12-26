# Drives the Windows app through UI Automation, the same way a screen reader does. Texts are English.
param([string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
New-Item smoke -ItemType Directory -Force | Out-Null
$script:shots = 0

$app = Start-Process $Exe -PassThru
Start-Sleep 25
$app.Refresh()
if ($app.HasExited) {
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = (Get-Date).AddMinutes(-3) } | Where-Object LevelDisplayName -eq 'Error' | Format-List Message
    throw "The app ended with code $($app.ExitCode)."
}
"Window: '$($app.MainWindowTitle)'"
$window = [Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)

function Shot($name) {
    $script:shots++
    $size = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $picture = New-Object Drawing.Bitmap $size.Width, $size.Height
    [Drawing.Graphics]::FromImage($picture).CopyFromScreen(0, 0, 0, 0, $picture.Size)
    $picture.Save("$PWD/smoke/windows-$($script:shots)-$name.png")
}

function Elements { $window.FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) }

function Tap($name) {
    foreach ($attempt in 1..10) {
        foreach ($element in (Elements | Where-Object { $_.Current.Name -eq $name })) {
            foreach ($pattern in [Windows.Automation.InvokePattern]::Pattern, [Windows.Automation.SelectionItemPattern]::Pattern) {
                $found = $null
                if ($element.TryGetCurrentPattern($pattern, [ref]$found)) {
                    if ($found -is [Windows.Automation.InvokePattern]) { $found.Invoke() } else { $found.Select() }
                    Start-Sleep 3
                    $app.Refresh()
                    if ($app.HasExited) { throw "The app crashed after '$name'." }
                    return
                }
            }
        }
        Start-Sleep 1
    }
    Shot 'missing'
    throw "'$name' cannot be used. Visible: $((Elements | ForEach-Object { $_.Current.Name } | Where-Object { $_ } | Select-Object -Unique) -join ' | ')"
}

Shot 'today'
Tap 'Add target'
Tap 'As fast as possible'
Shot 'goal'
Tap 'Save target'

# A reminder: this used to crash
Tap 'Open Navigation'
Shot 'menu'
Tap 'Reminders'
Tap 'Add reminder'
Shot 'reminders'
if ((Elements | Where-Object { $_.Current.Name -like '*turned off*' })) { throw 'Windows reports notifications as turned off.' }

# A second start only brings the first window to the front
$second = Start-Process $Exe -PassThru
if (-not $second.WaitForExit(20000)) { throw 'A second instance keeps running.' }
$app.Refresh()
if ($app.HasExited) { throw 'The second start ended the first instance.' }
'Everything works.'
