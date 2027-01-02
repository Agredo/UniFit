# Drives the Windows app through UI Automation, the same way a screen reader does. Texts are English.
param([string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type -Name Mouse -Namespace Win32 -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint x, uint y, uint data, System.UIntPtr extra);
'@
[Win32.Mouse]::SetProcessDPIAware() | Out-Null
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

# MAUI gives the menu entries no names of their own, so they are clicked by position.
function OpenMenu($index) {
    Tap 'Open Navigation'
    Shot 'menu'
    $entries = @(Elements | Where-Object { $_.Current.Name -like '*ShellFlyoutItemView' -and $_.Current.ControlType -eq [Windows.Automation.ControlType]::ListItem })
    "Menu entries: $($entries.Count)"
    $box = $entries[$index].Current.BoundingRectangle
    [Win32.Mouse]::SetCursorPos($box.X + ($box.Width / 2), $box.Y + ($box.Height / 2)) | Out-Null
    [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep 4
}

# Types into the search field and opens an exercise. The 3D engine needs a while to start on a machine without a graphics card.
function OpenExercise($name, $shot) {
    $edit = $window.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Edit))
    $edit.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($name)
    Start-Sleep 3
    Tap $name

    # The tour of the page scrolls down and covers the figure
    Start-Sleep 3
    if (Elements | Where-Object { $_.Current.Name -eq 'Got it' }) { Tap 'Got it' }
    foreach ($element in Elements) {
        $scroll = $null
        if ($element.TryGetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern, [ref]$scroll) -and $scroll.Current.VerticallyScrollable) { $scroll.SetScrollPercent(-1, 0) }
    }

    foreach ($wait in 1..3) { Start-Sleep 20; Shot "$shot-$wait" }
    $failure = Elements | Where-Object { $_.Current.Name -like '3D: *' } | Select-Object -First 1
    if ($failure) { throw "The 3D figure failed: $($failure.Current.Name)" }
    Tap 'Back'
    Start-Sleep 3
}

function Choose($field, $option) {
    $box = Elements | Where-Object { $_.Current.Name -eq $field -and $_.Current.ControlType -eq [Windows.Automation.ControlType]::ComboBox } | Select-Object -First 1
    if (!$box) { Shot 'missing'; throw "There is no choice '$field' on this page." }
    $box.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    Start-Sleep 2
    Tap $option
}

Shot 'welcome'
Tap 'Next'
Shot 'welcome-focus'
foreach ($choice in 'A strong core and back', 'I am just starting') { Tap $choice; Tap 'Next' }
Tap 'Next'
Tap 'No plan yet'
Tap 'Next'
Tap 'Next'
Tap 'Get started'
Shot 'tour-week'
Tap 'Next'
Shot 'tour-goal'
Tap 'Next'
Tap 'Done'
Shot 'today'
Tap 'Add goal'
Tap 'Fast'
Shot 'goal'
Tap 'Save goal'

# The 3D figure. The last menu entries are only within reach in a large window.
$window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState([Windows.Automation.WindowVisualState]::Maximized)
Start-Sleep 2
OpenMenu 2
OpenExercise 'Push-up' '3d-male'
OpenMenu 9
Choose 'Figure' '3D, female'
Shot 'settings'
OpenMenu 2
OpenExercise 'Deadlift' '3d-female'

# A reminder: this used to crash
OpenMenu 6
Tap 'Add reminder'
Shot 'reminders'
if ((Elements | Where-Object { $_.Current.Name -like '*turned off*' })) { throw 'Windows reports notifications as turned off.' }

# Windows really has the toast, and it shows one with the same link
$check = @'
[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null
$notifier = [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('AgredoApplication.UniFit')
$planned = @($notifier.GetScheduledToastNotifications() | ForEach-Object { $_ })
"Planned: $($planned.Count)"
if ($planned.Count -eq 0) { exit 1 }
$planned[0].Content.GetXml()

# The same toast, due in a few seconds
$notifier.AddToSchedule([Windows.UI.Notifications.ScheduledToastNotification]::new($planned[0].Content, [DateTimeOffset]::Now.AddSeconds(8)))
Start-Sleep 20
function Shown($id) { @([Windows.UI.Notifications.ToastNotificationManager]::History.GetHistory($id) | ForEach-Object { $_ }).Count }
$shown = Shown 'AgredoApplication.UniFit'
"Shown: $shown"
if ($shown -eq 0) {
    # Does this machine show any toasts at all? PowerShell is a program Windows knows.
    $known = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\WindowsPowerShell\v1.0\powershell.exe'
    [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($known).Show([Windows.UI.Notifications.ToastNotification]::new($planned[0].Content))
    Start-Sleep 5
    $control = Shown $known
    "Shown for PowerShell: $control"
    if ($control -gt 0) { exit 2 }
    'This machine does not show toasts, so delivery cannot be checked here.'
}
'@
Set-Content toast.ps1 $check
powershell.exe -NoProfile -ExecutionPolicy Bypass -File toast.ps1
if ($LASTEXITCODE -ne 0) { throw "The toast check failed with code $LASTEXITCODE." }

# A click on the toast opens this link, which has to bring the minimized window back
$pattern = $window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern)
$pattern.SetWindowVisualState([Windows.Automation.WindowVisualState]::Minimized)
Start-Sleep 2
Start-Process 'unifit:'
Start-Sleep 8
"Window after the link: $($pattern.Current.WindowVisualState)"
if ($pattern.Current.WindowVisualState -eq [Windows.Automation.WindowVisualState]::Minimized) { throw 'The link does not bring the window back.' }

# A second start only brings the first window to the front
$second = Start-Process $Exe -PassThru
if (-not $second.WaitForExit(20000)) { throw 'A second instance keeps running.' }
$app.Refresh()
if ($app.HasExited) { throw 'The second start ended the first instance.' }
'Everything works.'
