# Ubuntu equivalent: tools/playtest/preflight.sh (runs the Linux build; same budgets and report).
# Pre-itch preflight: deterministic go/no-go checks on a built Hardlight Raid, run before every itch.io push or on demand.
#   powershell -File tools/playtest/preflight.ps1                       # the default Windows build in unity/Builds/Hardlight-Win64
#   powershell -File tools/playtest/preflight.ps1 -Exe PATH\Metr0niks-Hardlight.exe
#   powershell -File tools/playtest/preflight.ps1 -Editor               # also the Editor checks (needs the Editor on this worktree CLOSED)
#   powershell -File tools/playtest/preflight.ps1 -RecordHash           # after a deliberate sim change: write the new tick-3600 hash into preflight-budgets.json
#   powershell -File tools/playtest/build.ps1 -Only win -Preflight      # build, preflight, and only then -Push
# Checks (pass lines in preflight-budgets.json):
#   1. Editor (with -Editor): every Assets/Hardlight shader compiles, HlShaderRefs holds every required shader, no material
#      on the error shader (Hardlight.Runtime.HlPreflightShaders); then the golden state-hash EditMode tests, so the sim is
#      still deterministic for co-op.
#   2. Build: folder size.
#   3. Player: the build plays one solo level-1 raid on a fixed seed with the autopilot (HlPreflightProbe): boot and load
#      times, frame times and hitches, memory, errors and exceptions, renderers on a broken shader.
# Same seed, same autopilot, same district, so two runs differ only by the machine. Output: unity/Builds/preflight/
# (report.md, player.json, logs). Exit 1 on any failure.
param(
    [string]$Exe = (Join-Path $PSScriptRoot '..\..\unity\Builds\Hardlight-Win64\Metr0niks-Hardlight.exe'),
    [string]$Unity = 'F:\Unity\Installs\6000.6.5f1\Editor\Unity.exe',
    [switch]$Editor,
    [switch]$RecordHash,
    [int]$Seed = 4242,
    [int]$Seconds = 90,
    [int]$Width = 1920, [int]$Height = 1080
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$project = Join-Path $repo 'unity'
$out = Join-Path $project 'Builds\preflight'
New-Item -ItemType Directory -Force $out | Out-Null
$budget = Get-Content (Join-Path $PSScriptRoot 'preflight-budgets.json') -Raw | ConvertFrom-Json
$rows = New-Object System.Collections.Generic.List[object]
$fail = $false
function Add-Row($check, $value, $max, $unit = '') {
    $ok = ($null -ne $value) -and ([double]$value -le [double]$max)
    if (-not $ok) { $script:fail = $true }
    $rows.Add([pscustomobject]@{ Check = $check; Value = "$value$unit"; Max = "$max$unit"; Result = $(if ($ok) { 'pass' } else { 'FAIL' }) })
}
$notes = New-Object System.Collections.Generic.List[string]

# 1. Editor checks
if ($Editor) {
    $shaderOut = Join-Path $out 'shaders.txt'; $log = Join-Path $out 'editor-shaders.log'
    Remove-Item -ErrorAction SilentlyContinue $shaderOut
    Write-Host 'Editor: shader compile check'
    $p = Start-Process $Unity -Wait -PassThru -NoNewWindow -ArgumentList @('-batchmode', '-quit', '-projectPath', "`"$project`"", '-logFile', "`"$log`"",
        '-executeMethod', 'Hardlight.Runtime.HlPreflightShaders.Run', '-hlPreflightOut', "`"$shaderOut`"")
    $problems = if (Test-Path $shaderOut) { @(Get-Content $shaderOut | Select-Object -Skip 1) } else { @("no result; see $log") }
    Add-Row 'Shaders compile (Editor)' $problems.Count 0 ' problems'
    $problems | Select-Object -First 10 | ForEach-Object { $notes.Add("shader: $_") }

    $xml = Join-Path $out 'golden-hash.xml'; $log = Join-Path $out 'editor-tests.log'
    Remove-Item -ErrorAction SilentlyContinue $xml
    Write-Host 'Editor: golden state-hash tests'
    $p = Start-Process $Unity -Wait -PassThru -NoNewWindow -ArgumentList @('-batchmode', '-projectPath', "`"$project`"", '-logFile', "`"$log`"",
        '-runTests', '-testPlatform', 'EditMode', '-testFilter', 'HardlightGoldenHashTests', '-testResults', "`"$xml`"")
    $failed = 99
    if (Test-Path $xml) { $run = ([xml](Get-Content $xml -Raw)).'test-run'; $failed = [int]$run.failed; if ([int]$run.total -eq 0) { $failed = 99; $notes.Add('golden hash: no tests ran') } }
    else { $notes.Add("golden hash: no result; see $log") }
    Add-Row 'Golden state hashes (EditMode)' $failed 0 ' failed'
}

# 2. Build size
$Exe = Resolve-Path $Exe
$dir = Split-Path $Exe
$mb = [math]::Round(((Get-ChildItem $dir -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 0)
Add-Row 'Build folder size' $mb $budget.buildMB.max ' MB'

# 3. Player run
$json = Join-Path $out 'player.json'; $log = Join-Path $out 'player.log'; $save = Join-Path $out 'save'
Remove-Item -Recurse -ErrorAction SilentlyContinue $json, $log, $save
Write-Host "Player: solo raid, seed $Seed, $Seconds s at ${Width}x$Height"
$p = Start-Process $Exe -PassThru -ArgumentList @('-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height,
    '-hlpreflight', "`"$json`"", '-hlseed', $Seed, '-hlpreflightsecs', $Seconds, '-hlsavedir', "`"$save`"", '-logFile', "`"$log`"")
if (-not $p.WaitForExit(($Seconds + 120) * 1000)) { Stop-Process $p -Force -ErrorAction SilentlyContinue; $notes.Add('player: timed out and was killed') }
if (-not (Test-Path $json)) {
    $fail = $true; $notes.Add("player: wrote no report; see $log")
} else {
    $r = Get-Content $json -Raw | ConvertFrom-Json
    if (-not $r.finished) { $fail = $true; $notes.Add("player: $($r.note)") }
    Add-Row 'Boot to title' ([math]::Round($r.bootToTitleS, 1)) $budget.bootToTitleS.max ' s'
    Add-Row 'Drop in to first tick' ([math]::Round($r.dropInToFirstTickS, 2)) $budget.dropInToFirstTickS.max ' s'
    Add-Row 'Raid build (Restart)' ([math]::Round($r.raidBuildMs, 0)) $budget.raidBuildMs.max ' ms'
    Add-Row 'Frame average' ([math]::Round($r.frameAvgMs, 2)) $budget.frameAvgMs.max ' ms'
    Add-Row 'Frame p99' ([math]::Round($r.frameP99Ms, 2)) $budget.frameP99Ms.max ' ms'
    Add-Row 'Worst frame' ([math]::Round($r.frameMaxMs, 1)) $budget.frameMaxMs.max ' ms'
    Add-Row 'Hitches over 50 ms' $r.hitches50Ms $budget.hitches50Ms.max
    Add-Row 'Reserved memory' $r.reservedMB $budget.reservedMB.max ' MB'
    Add-Row 'Errors in log' $r.errors $budget.errors.max
    Add-Row 'Exceptions in log' $r.exceptions $budget.exceptions.max
    Add-Row 'Broken shaders in play' $r.badShaders.Count $budget.badShaders.max
    # Determinism in the build: the same seed and autopilot must reach the pinned StateHash at tick 3600.
    $pin = $budget.hash3600
    if ($r.hashAtTick3600 -eq '') { $fail = $true; $notes.Add('hash: the raid never reached tick 3600') }
    elseif ($r.hashTick -ne 3600) { $notes.Add("hash: read at tick $($r.hashTick), not 3600 (a slow frame stepped past it); not compared") }
    elseif ($RecordHash -and $Seed -eq $pin.seed) {
        $pin.windows = "$($r.hashAtTick3600)"
        $budget | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $PSScriptRoot 'preflight-budgets.json') -Encoding utf8
        $notes.Add("hash: recorded $($r.hashAtTick3600) for seed $Seed; commit preflight-budgets.json and say which rule changed")
    }
    elseif ($Seed -eq $pin.seed) {
        $same = "$($r.hashAtTick3600)" -eq "$($pin.windows)"
        if (-not $same) { $notes.Add("hash: $($r.hashAtTick3600), pinned $($pin.windows). If sim rules changed on purpose, re-record with -RecordHash") }
        Add-Row 'State hash at tick 3600 matches pin' $(if ($same) { 0 } else { 1 }) 0 ' diff'
    }
    $r.firstErrors | ForEach-Object { $notes.Add("log: $_") }
    $r.badShaders | ForEach-Object { $notes.Add("shader: $_") }
    $notes.Add("info: $($r.build); $($r.gpu); $($r.width)x$($r.height); $($r.frames) frames, $([math]::Round($r.fpsAvg,0)) fps avg, p95 $([math]::Round($r.frameP95Ms,1)) ms; tick $($r.ticks), wave $($r.wave), $($r.raidState); hash@3600 $($r.hashAtTick3600); $($r.renderers) renderers, $($r.materials) materials")
}

$verdict = if ($fail) { 'NO-GO' } else { 'GO' }
$sha = (git -C $repo rev-parse --short HEAD).Trim()
$md = @("# Preflight $verdict ($sha, $(Get-Date -Format 'yyyy-MM-dd HH:mm'))", '', '| Check | Value | Max | Result |', '| --- | --- | --- | --- |')
$rows | ForEach-Object { $md += "| $($_.Check) | $($_.Value) | $($_.Max) | $($_.Result) |" }
if ($notes.Count) { $md += ''; $notes | ForEach-Object { $md += "- $_" } }
$md | Set-Content (Join-Path $out 'report.md') -Encoding utf8
$rows | Format-Table -AutoSize | Out-String | Write-Host
$notes | ForEach-Object { Write-Host $_ }
Write-Host "Preflight $verdict. Report: $(Join-Path $out 'report.md')"
if ($fail) { exit 1 }
exit 0
