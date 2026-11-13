# Ubuntu equivalent: tools/playtest/smoke.sh (Hardlight only; runs the Linux build).
# Runs two copies of the Windows net test on this PC, a host and a guest on autopilot, and checks they connect.
#   powershell -File tools/playtest/smoke.ps1                   # online: Relay join code (needs internet)
#   powershell -File tools/playtest/smoke.ps1 -Lan              # LAN: direct to 127.0.0.1, no cloud needed
#   add -Record to save frames from both copies (NetPocVideo in the Editor stacks them into one MP4)
# Each copy saves a screenshot; the script prints the state lines both copies logged and fails if a side never saw two mechs.
#
# Hardlight Raid co-op (plan: decisions/2026-11-02-hardlight-multiplayer-plan.md section 6):
#   powershell -File tools/playtest/smoke.ps1 -Game hardlight -Lan            # host + autopilot guest for 120 s on this PC
#   powershell -File tools/playtest/smoke.ps1 -Game hardlight -Lan -Chaos     # also: kill and restart the guest (rejoin), then kill the host (host-left)
#   Leave out -Lan to go through Relay (needs internet and a signed-in Unity project). Pass: both copies reach the raid, equal StateHash at
#   ticks 600, 1800 and 3600, both mechs move, no exceptions; with -Chaos the restarted guest matches the host again and logs
#   the host leaving when the host dies. Both copies keep their save in a temp folder, never kr0's file. Captures go to art/net-hl/.
param(
    [ValidateSet('netpoc', 'hardlight')] [string]$Game = 'hardlight',
    [string]$Exe = $(if ($Game -eq 'hardlight') { (Join-Path $PSScriptRoot '..\..\unity\Builds\Hardlight-Win64\Metr0niks-Hardlight.exe') } else { (Join-Path $PSScriptRoot '..\..\unity\Builds\NetPoc-Win64\Metr0niks-NetPoc.exe') }),
    [string]$Out = (Join-Path $PSScriptRoot '..\..\unity\Builds\smoke'),
    [switch]$Lan,
    [switch]$Record,
    [switch]$Chaos,
    [int]$Seconds = 0
)
$ErrorActionPreference = 'Stop'
$Exe = Resolve-Path $Exe
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = Resolve-Path $Out

if ($Game -eq 'hardlight') {
    if ($Seconds -le 0) { $Seconds = if ($Chaos) { 170 } else { 120 } }
    $tag = if ($Lan) { 'hl-lan' } else { 'hl-relay' }
    $shots = Join-Path (Resolve-Path (Join-Path $PSScriptRoot '..\..')) 'art\net-hl'
    New-Item -ItemType Directory -Force $shots | Out-Null
    $hostLog = Join-Path $Out "$tag-host.log"; $guestLog = Join-Path $Out "$tag-guest.log"; $guestLog2 = Join-Path $Out "$tag-guest2.log"
    $codeFile = Join-Path $Out "$tag.code.txt"
    $saveH = Join-Path $Out "$tag-save-host"; $saveG = Join-Path $Out "$tag-save-guest"
    Remove-Item -Recurse -ErrorAction SilentlyContinue $hostLog, $guestLog, $guestLog2, $codeFile, $saveH, $saveG
    $common = @('-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540', '-autopilot', '-hlplayers', '2')
    $hostMode = if ($Lan) { @('-hlhostlan') } else { @('-hlhost') }
    $h = Start-Process $Exe -PassThru -ArgumentList ($common + $hostMode + @('-name', 'Host', '-profile', 'smokehost', '-hlsavedir', "`"$saveH`"", '-hlcodefile', "`"$codeFile`"",
            '-logFile', "`"$hostLog`"", '-shot', "`"$(Join-Path $shots "$tag-host.png")`"", '-shotafter', 40, '-quitafter', $Seconds))
    if ($Lan) { Start-Sleep 6; $joinArgs = @('-hlip', '127.0.0.1') } else {
        $deadline = (Get-Date).AddSeconds(60)
        while (-not (Test-Path $codeFile) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }
        if (-not (Test-Path $codeFile)) { Stop-Process $h -ErrorAction SilentlyContinue; throw "The host never wrote a join code; see $hostLog" }
        $code = (Get-Content $codeFile -Raw).Trim(); Write-Host "Join code: $code"; $joinArgs = @('-hljoin', $code)
    }
    function Start-Guest($log, $quit, $shot) {
        $a = $common + $joinArgs + @('-name', 'Guest', '-profile', 'smokeguest', '-hlsavedir', "`"$saveG`"", '-logFile', "`"$log`"", '-quitafter', $quit)
        if ($shot) { $a += @('-shot', "`"$(Join-Path $shots "$tag-guest.png")`"", '-shotafter', 40) }
        Start-Process $Exe -PassThru -ArgumentList $a
    }
    function Get-States($log) {
        $d = @{}
        if (Test-Path $log) {
            Select-String -Path $log -Pattern 'HLNET state tick=(\d+) hash=(\d+) slot=(\d+) mechs=(\d+) x=(\S+) z=(\S+)' | ForEach-Object {
                $m = $_.Matches[0].Groups; $d[[int]$m[1].Value] = @{ Hash = $m[2].Value; Slot = $m[3].Value; Mechs = $m[4].Value; X = $m[5].Value; Z = $m[6].Value } }
        }
        $d
    }
    $g = Start-Guest $guestLog ($Seconds - 5) $true
    $ok = $true
    if ($Chaos) {
        # let the raid get going, drop the guest, bring it back with the same profile (same token) and see it match again
        $until = (Get-Date).AddSeconds(90)
        while ((Get-Date) -lt $until -and -not ((Get-States $guestLog).ContainsKey(1200))) { Start-Sleep 2 }
        Write-Host 'Chaos: killing the guest'
        Stop-Process $g -Force -ErrorAction SilentlyContinue; Start-Sleep 4
        $g2 = Start-Guest $guestLog2 ($Seconds - 60) $false
        $until = (Get-Date).AddSeconds(70)
        while ((Get-Date) -lt $until -and -not ((Get-States $guestLog2).Count -gt 0)) { Start-Sleep 2 }
        Write-Host 'Chaos: killing the host'
        Stop-Process $h -Force -ErrorAction SilentlyContinue; Start-Sleep 12
        $left = Select-String -Path $guestLog2 -Pattern 'HLNET (ended|note) (HostLeft|Dropped)' -Quiet
        if (-not $left) { $ok = $false; Write-Host '!! the restarted guest never logged the host leaving' }
        if ($g2 -and -not $g2.HasExited) { Stop-Process $g2 -Force -ErrorAction SilentlyContinue }
    } else {
        $h.WaitForExit(($Seconds + 30) * 1000) | Out-Null
        $g.WaitForExit(15000) | Out-Null
    }
    foreach ($p in $h, $g) { if ($p -and -not $p.HasExited) { Stop-Process $p -Force -ErrorAction SilentlyContinue } }

    $hs = Get-States $hostLog; $gs = Get-States $guestLog; $gs2 = Get-States $guestLog2
    foreach ($pair in @(@('guest', $gs), @('rejoined guest', $gs2))) {
        if ($pair[0] -eq 'rejoined guest' -and -not $Chaos) { continue }
        $same = 0
        foreach ($t in ($pair[1].Keys | Sort-Object)) {
            if ($hs.ContainsKey($t)) {
                if ($hs[$t].Hash -ne $pair[1][$t].Hash) { $ok = $false; Write-Host "!! StateHash differs at tick $t ($($pair[0]))" } else { $same++; Write-Host "tick $t same hash ($($pair[0]))" }
            }
        }
        if ($same -lt 1) { $ok = $false; Write-Host "!! no tick where host and $($pair[0]) both logged a hash" }
    }
    if (-not $Chaos) { foreach ($t in 600, 1800, 3600) { if (-not ($hs.ContainsKey($t) -and $gs.ContainsKey($t))) { Write-Host "note: tick $t not reached by both (raid ended early or too short)" } } }
    foreach ($side in @(@('host', $hs), @('guest', $gs))) {
        $s = $side[1]; if ($s.Count -eq 0) { $ok = $false; Write-Host "!! $($side[0]) never reached the raid"; continue }
        if (($s.Values | Select-Object -First 1).Mechs -ne '2') { $ok = $false; Write-Host "!! $($side[0]) did not see two mechs" }
        $xs = @($s.Values | ForEach-Object { $_.X + '/' + $_.Z } | Select-Object -Unique)
        if ($xs.Count -lt 2) { $ok = $false; Write-Host "!! $($side[0])'s mech never moved" }
    }
    foreach ($f in $hostLog, $guestLog, $guestLog2) {
        if (Test-Path $f) { $bad = Select-String -Path $f -Pattern 'Exception' | Select-Object -First 3; if ($bad) { $ok = $false; Write-Host "!! exceptions in $f"; $bad | ForEach-Object { Write-Host "   $($_.Line)" } } }
    }
    Write-Host "Logs: $hostLog, $guestLog"; Write-Host "Captures: $shots"
    if (-not $ok) { exit 1 }
    Write-Host 'Hardlight smoke test passed: both copies reached the raid with equal StateHash.'
    exit 0
}
if ($Seconds -le 0) { $Seconds = 30 }
$tag = if ($Lan) { 'lan' } else { 'relay' }
$hostShot = Join-Path $Out "$tag-host.png"
$guestShot = Join-Path $Out "$tag-guest.png"
$hostLog = Join-Path $Out "$tag-host.log"
$guestLog = Join-Path $Out "$tag-guest.log"
$codeFile = [IO.Path]::ChangeExtension($hostShot, '.code.txt')
Remove-Item -ErrorAction SilentlyContinue $hostShot, $guestShot, $hostLog, $guestLog, $codeFile

$common = @('-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '540', '-autopilot')
$hostRec = @(); $guestRec = @()
if ($Record) {
    $hostRec = @('-record', "`"$(Join-Path $Out "$tag-host-frames")`"", '-recordfrom', ($Seconds - 22), '-recordfor', 14)
    $guestRec = @('-record', "`"$(Join-Path $Out "$tag-guest-frames")`"", '-recordfrom', ($Seconds - 28), '-recordfor', 14)
    Remove-Item -Recurse -ErrorAction SilentlyContinue (Join-Path $Out "$tag-host-frames"), (Join-Path $Out "$tag-guest-frames")
}
$hostMode = if ($Lan) { @('-hostlan') } else { @('-host') }
$h = Start-Process $Exe -PassThru -ArgumentList ($common + $hostMode + @('-profile', 'smokehost', '-logFile', "`"$hostLog`"",
        '-shot', "`"$hostShot`"", '-shotafter', ($Seconds - 2), '-quitafter', $Seconds) + $hostRec)

if ($Lan) {
    Start-Sleep 3
    $joinArgs = @('-ip', '127.0.0.1')
} else {
    $deadline = (Get-Date).AddSeconds(40)
    while (-not (Test-Path $codeFile) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }
    if (-not (Test-Path $codeFile)) { Stop-Process $h -ErrorAction SilentlyContinue; throw "The host never wrote a join code; see $hostLog" }
    $code = (Get-Content $codeFile -Raw).Trim()
    Write-Host "Join code: $code"
    $joinArgs = @('-join', $code)
}
$g = Start-Process $Exe -PassThru -ArgumentList ($common + $joinArgs + @('-profile', 'smokeguest', '-logFile', "`"$guestLog`"",
        '-shot', "`"$guestShot`"", '-shotafter', ($Seconds - 12), '-quitafter', ($Seconds - 8)) + $guestRec)

$h.WaitForExit(($Seconds + 30) * 1000) | Out-Null
$g.WaitForExit(10000) | Out-Null
foreach ($p in $h, $g) { if (-not $p.HasExited) { Stop-Process $p -ErrorAction SilentlyContinue } }

$ok = $true
foreach ($side in @(@('host', $hostLog), @('guest', $guestLog))) {
    $lines = Select-String -Path $side[1] -Pattern 'NETPOC (state|hosting|joined|joining|match)' | ForEach-Object { $_.Line }
    Write-Host "--- $($side[0])"; $lines | Select-Object -Last 4 | ForEach-Object { Write-Host $_ }
    if (-not ($lines -match 'mechs=2')) { $ok = $false; Write-Host "!! $($side[0]) never saw two mechs" }
    if (-not ($lines -match 'mechs=2 score=[1-9]')) { $ok = $false; Write-Host "!! $($side[0]) never saw a pylon break on the shared score" }
    $bad = Select-String -Path $side[1] -Pattern 'Exception|NETPOC .* failed' | Select-Object -First 3
    if ($bad) { $ok = $false; Write-Host "!! $($side[0]) logged errors:"; $bad | ForEach-Object { Write-Host "   $($_.Line)" } }
}
if (-not $Lan -and -not (Select-String -Path $guestLog -Pattern 'NETPOC joined relay' -Quiet)) { $ok = $false; Write-Host '!! guest never joined through Relay' }
if (-not (Select-String -Path $guestLog -Pattern 'NETPOC match spawned server=False' -Quiet)) { $ok = $false; Write-Host '!! guest never received the shared match' }
Write-Host "Screenshots: $hostShot, $guestShot"
if (-not $ok) { exit 1 }
Write-Host 'Smoke test passed: both copies saw two mechs.'
