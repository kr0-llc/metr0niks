# The QA pass on the real Windows build: one solo raid on autopilot for 120 s, with the log, process samples and four captures.
#   powershell -File tools/qa/run.ps1                      # the build in F:\Developer\Metr0niks-hardlight-build
#   powershell -File tools/qa/run.ps1 -Exe path\to\Metr0niks-Hardlight.exe -Seconds 90
# Launches the same way tools/playtest/smoke.ps1 -Game hardlight does (-hlsolo -autopilot, a temp save folder, -logFile, -quitafter),
# then writes feedback/synthetic/qa/build/:
#   summary.json      exit state, error lines, sim tick rate and CPU / memory samples every 10 s, the raid progress lines
#   capture-1..4.png  the game window at 25%, 50%, 75% and 95% of the run (screen grab of the window; needs it visible and unobscured)
#   native.png        the build's own -shot at 40 s (works even when the window is covered)
#   player-trimmed.log  errors, exceptions, warnings and HLNET lines only
# The build does not expose render fps; the sim tick rate (ticks per wall second against the nominal 60) stands in for it.
param(
    [string]$Exe = 'F:\Developer\Metr0niks-hardlight-build\unity\Builds\Hardlight-Win64\Metr0niks-Hardlight.exe',
    [string]$Out = (Join-Path $PSScriptRoot '..\..\feedback\synthetic\qa\build'),
    [int]$Seconds = 120
)
$ErrorActionPreference = 'Stop'
$Exe = Resolve-Path $Exe
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = Resolve-Path $Out
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('hl-qa-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $tmp | Out-Null
$log = Join-Path $tmp 'Player.log'; $save = Join-Path $tmp 'save'; $native = Join-Path $Out 'native.png'
Remove-Item -ErrorAction SilentlyContinue (Join-Path $Out 'capture-*.png'), $native, (Join-Path $Out 'summary.json'), (Join-Path $Out 'player-trimmed.log')

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class HlQaWin {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
'@
[void][HlQaWin]::SetProcessDPIAware()

function Grab($proc, $path) {
    try {
        $proc.Refresh(); $h = $proc.MainWindowHandle
        if ($h -eq [IntPtr]::Zero) { return $false }
        $r = New-Object HlQaWin+RECT
        [void][HlQaWin]::GetWindowRect($h, [ref]$r)
        $w = $r.Right - $r.Left; $ht = $r.Bottom - $r.Top
        if ($w -lt 100 -or $ht -lt 100) { return $false }
        $bmp = New-Object System.Drawing.Bitmap $w, $ht
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CopyFromScreen($r.Left, $r.Top, 0, 0, $bmp.Size)
        $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
        return $true
    } catch { return $false }
}

$launch = @('-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540', '-hlsolo', '-autopilot', '-hlsavedir', "`"$save`"",
    '-logFile', "`"$log`"", '-shot', "`"$native`"", '-shotafter', 40, '-quitafter', $Seconds)
$started = Get-Date
$p = Start-Process $Exe -PassThru -ArgumentList $launch
$samples = @(); $caps = @(); $lastTick = 0; $lastAt = $started; $mark = 1
$capAt = @(0.25, 0.5, 0.75, 0.95) | ForEach-Object { [int]($Seconds * $_) }
$deadline = $started.AddSeconds($Seconds + 40)
while (-not $p.HasExited -and (Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 1
    $el = ((Get-Date) - $started).TotalSeconds
    if ($mark -le 4 -and $el -ge $capAt[$mark - 1]) {
        $f = Join-Path $Out "capture-$mark.png"
        $caps += [pscustomobject]@{ n = $mark; atSec = [int]$el; file = "capture-$mark.png"; ok = (Grab $p $f) }
        $mark++
    }
    if ([int]$el % 10 -eq 0) {
        $tick = 0
        if (Test-Path $log) {
            $m = Select-String -Path $log -Pattern 'HLNET solo tick=(\d+) wave=(\d+)' | Select-Object -Last 1
            if ($m) { $tick = [int]$m.Matches[0].Groups[1].Value; $wave = [int]$m.Matches[0].Groups[2].Value }
        }
        $now = Get-Date; $dtw = ($now - $lastAt).TotalSeconds
        $rate = if ($dtw -gt 0 -and $tick -gt $lastTick) { [math]::Round(($tick - $lastTick) / $dtw, 1) } else { $null }
        $pp = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
        if ($pp) { $samples += [pscustomobject]@{ sec = [int]$el; simTick = $tick; simTicksPerSec = $rate; cpuSec = [math]::Round($pp.CPU, 1); workingSetMB = [int]($pp.WorkingSet64 / 1MB) } }
        $lastTick = $tick; $lastAt = $now
    }
}
$timedOut = -not $p.HasExited
if ($timedOut) { Stop-Process $p -Force -ErrorAction SilentlyContinue }
Start-Sleep -Milliseconds 500

$errors = @(); $lines = @()
if (Test-Path $log) {
    $all = Get-Content $log
    $lines = $all | Where-Object { $_ -match 'Exception|Error|error CS|Assertion|NullReference|HLNET|Warning|WARNING' }
    $errors = $all | Where-Object { $_ -match 'Exception|NullReference|Assertion failed|^Error|\[Error\]' } | Select-Object -First 50
    $lines | Select-Object -First 400 | Set-Content (Join-Path $Out 'player-trimmed.log') -Encoding utf8
}
$ticks = @($samples | Where-Object { $_.simTicksPerSec } | ForEach-Object { $_.simTicksPerSec })
$summary = [ordered]@{
    exe = "$Exe"; seconds = $Seconds; launchedAt = $started.ToString('s'); timedOut = $timedOut; exitCode = $(if ($timedOut) { $null } else { $p.ExitCode })
    errorLineCount = @($errors).Count; errors = @($errors)
    simTicksPerSecMin = $(if ($ticks.Count) { ($ticks | Measure-Object -Minimum).Minimum } else { $null })
    simTicksPerSecMean = $(if ($ticks.Count) { [math]::Round(($ticks | Measure-Object -Average).Average, 1) } else { $null })
    nominalSimTicksPerSec = 60
    samples = @($samples); captures = @($caps)
    nativeShot = $(if (Test-Path $native) { 'native.png' } else { $null })
    raidProgress = @($lines | Where-Object { $_ -match 'HLNET solo' } | Select-Object -First 40)
    log = "player-trimmed.log"
}
$summary | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $Out 'summary.json') -Encoding utf8
Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $tmp
Write-Host "QA build run: $(@($errors).Count) error lines, sim rate mean $($summary.simTicksPerSecMean)/s, $(@($caps | Where-Object ok).Count) of 4 captures. Out: $Out"
if (@($errors).Count -gt 0 -or $timedOut) { exit 1 }
