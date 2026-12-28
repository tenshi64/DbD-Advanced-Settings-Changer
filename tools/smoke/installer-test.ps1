# Walks through the installer on a real Windows desktop, opens the installed app and removes it again.
param([Parameter(Mandatory)] [string] $Setup, [Parameter(Mandatory)] [string] $Output, [string] $Language = 'en')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Desktop {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
'@
[void][Desktop]::SetProcessDPIAware()
New-Item -ItemType Directory -Force $Output | Out-Null

function Shot([string]$name) {
    $size = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds.Size
    $bitmap = New-Object System.Drawing.Bitmap $size.Width, $size.Height
    [System.Drawing.Graphics]::FromImage($bitmap).CopyFromScreen(0, 0, 0, 0, $size)
    $bitmap.Save((Join-Path (Resolve-Path $Output) "$name.png"))
}
function Check([bool]$ok, [string]$what) {
    if ($ok) { Write-Host "ok: $what" } else { Shot 'installer-failure'; throw "FAILED: $what" }
}
function Wait-For([scriptblock]$condition, [int]$seconds = 30) {
    for ($i = 0; $i -lt $seconds * 2; $i++) {
        $result = & $condition
        if ($result) { return $result }
        Start-Sleep -Milliseconds 500
    }
}
function Press-Enter {
    [void][Desktop]::SetForegroundWindow($wizard.MainWindowHandle)
    Start-Sleep -Milliseconds 500
    [System.Windows.Forms.SendKeys]::SendWait('{ENTER}')
    Start-Sleep -Seconds 1
}

$name = 'DbD Settings Changer'
$folder = Join-Path $env:LOCALAPPDATA "Programs\$name"
$exe = Join-Path $folder "$name.exe"
$desktop = Join-Path ([Environment]::GetFolderPath('Desktop')) "$name.lnk"
$menu = Join-Path ([Environment]::GetFolderPath('Programs')) "$name.lnk"

Start-Process $Setup "/LANG=$Language", '/CURRENTUSER'
# Setup unpacks itself and shows the wizard from a second process.
$wizard = Wait-For { Get-Process | Where-Object { $_.ProcessName -like 'DbD-Settings-Changer-Setup*' -and $_.MainWindowHandle -ne 0 -and $_.MainWindowTitle } | Select-Object -First 1 }
Check ($null -ne $wizard) 'the installer opened'
Start-Sleep -Seconds 1
Shot "installer-$Language-1-welcome"
Press-Enter; Shot "installer-$Language-2-folder"
Press-Enter; Shot "installer-$Language-3-tasks"
Press-Enter; Shot "installer-$Language-4-ready"
Press-Enter
Check (Wait-For { (Test-Path $exe) -and (Test-Path $menu) }) 'the app and its Start menu shortcut are installed'
Start-Sleep -Seconds 3
Shot "installer-$Language-5-finished"
Check (Test-Path $desktop) 'the desktop shortcut is there'
Press-Enter

$app = Wait-For { Get-Process $name -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1 }
Check ($null -ne $app) 'the finish page opens the app'
Check ($app.Path -eq $exe) 'it is the installed copy'
[void]$app.CloseMainWindow()
Check $app.WaitForExit(5000) 'the app closes'

Start-Process (Join-Path $folder 'unins000.exe') '/VERYSILENT', '/SUPPRESSMSGBOXES' -Wait
Check (Wait-For { -not (Test-Path $folder) }) 'uninstalling removes the program folder'
Check (-not ((Test-Path $desktop) -or (Test-Path $menu))) 'uninstalling removes the shortcuts'
