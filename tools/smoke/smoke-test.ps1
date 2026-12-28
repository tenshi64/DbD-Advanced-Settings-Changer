# Starts the published exe on a real Windows desktop, works its title bar with the mouse and takes pictures.
param([Parameter(Mandatory)] [string] $Exe, [Parameter(Mandatory)] [string] $Output)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct Pt { public int X, Y; }
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Pt p);
}
'@
[void][Native]::SetProcessDPIAware()
New-Item -ItemType Directory -Force $Output | Out-Null

function Rect { $r = New-Object Native+Rect; [void][Native]::GetWindowRect($script:hwnd, [ref]$r); $r }
function Click([int]$fromRight, [int]$times = 1) {
    $r = Rect
    $top = [Math]::Max($r.Top, 0)
    $right = [Math]::Min($r.Right, [Native]::GetSystemMetrics(0))
    [void][Native]::SetCursorPos($right - $fromRight, $top + 22)
    Start-Sleep -Milliseconds 300
    $x = $right - $fromRight; $y = $top + 22
    $point = New-Object Native+Pt; $point.X = $x; $point.Y = $y
    # 0x84 is WM_NCHITTEST: 2 caption, 8 minimize, 9 maximize, 20 close.
    $hit = [Native]::SendMessage($hwnd, 0x84, [IntPtr]::Zero, [IntPtr](($y -shl 16) -bor $x))
    Write-Host "click at $x,$y in $($r.Left),$($r.Top),$($r.Right),$($r.Bottom): hit $hit, window $hwnd, under cursor $([Native]::WindowFromPoint($point)), foreground $([Native]::GetForegroundWindow())"
    for ($i = 0; $i -lt $times; $i++) {
        [Native]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
        [Native]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 80
    }
    Start-Sleep -Seconds 1
}
function Shot([string]$name) {
    $w = [Native]::GetSystemMetrics(0); $h = [Native]::GetSystemMetrics(1)
    $bitmap = New-Object System.Drawing.Bitmap $w, $h
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
    $bitmap.Save((Join-Path (Resolve-Path $Output) "$name.png"))
    if ($env:SMOKE_LOG_PICTURES) {
        $small = New-Object System.Drawing.Bitmap $bitmap, 1024, 768
        $stream = New-Object System.IO.MemoryStream
        $small.Save($stream, [System.Drawing.Imaging.ImageFormat]::Jpeg)
        Write-Host "PICTURE $name $([Convert]::ToBase64String($stream.ToArray()))"
    }
}
function Check([bool]$ok, [string]$what) {
    if ($ok) { Write-Host "ok: $what" } else { Shot 'failure'; throw "FAILED: $what" }
}
function Start-App {
    $script:process = Start-Process $Exe -PassThru
    for ($i = 0; $i -lt 60 -and $process.MainWindowHandle -eq 0; $i++) {
        Start-Sleep -Milliseconds 500
        Check (-not $process.HasExited) 'the app is alive'
        $process.Refresh()
    }
    $script:hwnd = $process.MainWindowHandle
    Check ($hwnd -ne 0) 'the window opened'
    [void][Native]::SetForegroundWindow($hwnd)
    Start-Sleep -Seconds 2
}

# 1. No game: version 4 crashed here with "SelectedIndex = 0".
Start-App
Check ((Rect).Top -ge 0) 'the title bar is on the screen'
Shot 'windows-no-game'
Click 23
Check $process.WaitForExit(5000) 'the close button closes the app'

# 2. With a game config.
$config = Join-Path $env:LOCALAPPDATA 'DeadByDaylight\Saved\Config\WindowsClient'
New-Item -ItemType Directory -Force $config | Out-Null
Set-Content (Join-Path $config 'GameUserSettings.ini') "[ScalabilityGroups]`r`nsg.ResolutionQuality=100.000000`r`nsg.ShadowQuality=2`r`nsg.TextureQuality=4"
Start-App
Shot 'windows-graphics'
Click 69
Check ([Native]::IsZoomed($hwnd)) 'the maximize button maximizes'
Shot 'windows-maximized'
Click 69
Check (-not [Native]::IsZoomed($hwnd)) 'the same button restores'
Click 400 2
Check ([Native]::IsZoomed($hwnd)) 'double-clicking the title bar maximizes'
Click 400 2
Check (-not [Native]::IsZoomed($hwnd)) 'double-clicking again restores'
Click 23
Check $process.WaitForExit(5000) 'the close button closes the app'
Check (Test-Path (Join-Path $env:LOCALAPPDATA 'DbD Settings Changer\Backups\Steam\*\GameUserSettings.ini')) 'the first backup was made'
