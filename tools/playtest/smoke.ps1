# Runs two copies of the Windows net test on this PC, a host and a guest on autopilot, and checks they connect.
#   powershell -File tools/playtest/smoke.ps1                   # online: Relay join code (needs internet)
#   powershell -File tools/playtest/smoke.ps1 -Lan              # LAN: direct to 127.0.0.1, no cloud needed
#   add -Record to save frames from both copies (NetPocVideo in the Editor stacks them into one MP4)
# Each copy saves a screenshot; the script prints the state lines both copies logged and fails if a side never saw two mechs.
param(
    [string]$Exe = (Join-Path $PSScriptRoot '..\..\unity\Builds\NetPoc-Win64\Metr0niks-NetPoc.exe'),
    [string]$Out = (Join-Path $PSScriptRoot '..\..\unity\Builds\smoke'),
    [switch]$Lan,
    [switch]$Record,
    [int]$Seconds = 30
)
$ErrorActionPreference = 'Stop'
$Exe = Resolve-Path $Exe
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = Resolve-Path $Out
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
