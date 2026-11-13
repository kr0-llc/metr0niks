# Ubuntu equivalent: tools/playtest/build.sh (same flags as --only/--dev/--preflight/--smoke/--push).
# Builds the Metr0niks two-player net test for people without the Unity Editor.
#   powershell -File tools/playtest/build.ps1              # Windows zip and WebGL folder
#   powershell -File tools/playtest/build.ps1 -Only win    # just Windows
#   powershell -File tools/playtest/build.ps1 -Only win -Dev   # a DEVELOPMENT build with the Hardlight dev console (backquote, -hlscenario, -hldev); output Builds/Hardlight-Dev-Win64, never for testers
#   powershell -File tools/playtest/build.ps1 -SmokeTest   # also run two copies here and check they connect
#   powershell -File tools/playtest/build.ps1 -Game hardlight -Only win -SmokeTest   # Hardlight Raid co-op (the default game; -Game netpoc is the legacy Net PoC and needs `npm run legacy on`)
# Close the Editor on this project first (batch mode needs the project lock), or run it from a second worktree.
#   powershell -File tools/playtest/build.ps1 -Game hardlight -Only win -Preflight   # Hardlight: the pre-itch preflight (preflight.ps1: shaders, load times, frame times, errors)
#   powershell -File tools/playtest/build.ps1 -SmokeTest -Push user/game   # then upload to itch.io with butler (a Hardlight push runs the preflight first)
# Output goes to unity/Builds/ (git-ignored). Nothing is uploaded unless you pass -Push.
param(
    [ValidateSet('all', 'win', 'webgl')] [string]$Only = 'all',
    [string]$Unity = 'F:\Unity\Installs\6000.6.5f1\Editor\Unity.exe',
    [ValidateSet('netpoc', 'hardlight')] [string]$Game = 'hardlight',
    [switch]$SmokeTest,
    [switch]$Dev,
    [switch]$Preflight,
    [string]$Push = ''
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$project = Join-Path $repo 'unity'
$builds = Join-Path $project 'Builds'
$stamp = Get-Date -Format 'yyyyMMdd-HHmm'
# -Game hardlight: Hardlight Raid co-op (Hardlight.Runtime.HardlightBuild); the default game now.
$hl = $Game -eq 'hardlight'
$cls = if ($hl) { 'Hardlight.Runtime.HardlightBuild' } else { 'NetPoc.EditorTools.NetPocBuild' }
$dirName = if ($hl) { if ($Dev) { 'Hardlight-Dev' } else { 'Hardlight' } } else { 'NetPoc' }
$exeName = if ($hl) { 'Metr0niks-Hardlight.exe' } else { 'Metr0niks-NetPoc.exe' }
$zipName = if ($hl) { if ($Dev) { 'Metr0niks-Hardlight-DEV' } else { 'Metr0niks-Hardlight' } } else { 'Metr0niks-NetTest' }
$sha = (git -C $repo rev-parse --short HEAD).Trim()
New-Item -ItemType Directory -Force $builds | Out-Null

function Invoke-UnityBuild($method, $out) {
    $log = Join-Path $builds "build-$method-$stamp.log"
    Write-Host "Building $method -> $out (log: $log)"
    $unityArgs = @('-batchmode', '-quit', '-projectPath', "`"$project`"", '-logFile', "`"$log`"",
        '-executeMethod', "$cls.$method", '-buildOutput', "`"$out`"")
    if ($hl) { $unityArgs += @('-hlBuildId', "$(Get-Date -Format 'yyyy-MM-dd').$sha") }   # the build id both copies must share
    if ($hl -and $Dev) { $unityArgs += '-hlDevBuild' }                                      # a development build: the dev console is compiled in (a release build has none)
    $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList $unityArgs
    if ($p.ExitCode -ne 0) { throw "Unity build $method failed (exit $($p.ExitCode)); see $log" }
    Select-String -Path $log -Pattern '(NETPOC|HLBUILD)' | ForEach-Object { Write-Host $_.Line }
}

# Windows' tar writes zips with forward-slash paths; PowerShell 5.1's Compress-Archive writes backslashes,
# which break on itch.io's HTML5 uploads and on non-Windows unzip.
function New-Zip($dir, $zip) {
    if (Test-Path $zip) { Remove-Item $zip }
    # The full path, so Git's own tar (no zip support) never wins on PATH.
    & "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $dir .
    if ($LASTEXITCODE -ne 0) { throw "zipping $dir failed" }
}

if ($Only -in 'all', 'win') {
    $win = Join-Path $builds "$dirName-Win64"
    if (Test-Path $win) { Remove-Item -Recurse -Force $win }
    Invoke-UnityBuild 'Windows' $win
    # Debug symbols and the burst debug folder are for us, not testers.
    Get-ChildItem $win -Directory -Filter '*DontShip*' | Remove-Item -Recurse -Force
    Copy-Item (Join-Path $PSScriptRoot $(if ($hl) { 'TESTERS-HARDLIGHT.md' } else { 'TESTERS.md' })) (Join-Path $win 'READ ME FIRST.txt')
    $zip = Join-Path $builds "$zipName-win64-$stamp-$sha.zip"
    New-Zip $win $zip
    Write-Host ("Windows zip: {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))
}

if ($Only -in 'all', 'webgl') {
    $web = Join-Path $builds "$dirName-WebGL"
    # A local web server (or an open browser tab) left on the old folder blocks deleting it; build beside it instead.
    if (Test-Path $web) {
        try { Remove-Item -Recurse -Force $web -ErrorAction Stop } catch { $web = Join-Path $builds "$dirName-WebGL-$stamp" }
    }
    Invoke-UnityBuild 'WebGL' $web
    $zip = Join-Path $builds "$zipName-webgl-$stamp-$sha.zip"
    New-Zip $web $zip
    Write-Host ("WebGL zip (upload as an itch.io HTML5 game, or serve the folder): {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))
}

if ($SmokeTest) {
    & (Join-Path $PSScriptRoot 'smoke.ps1') -Game $Game -Exe (Join-Path $builds (Join-Path "$dirName-Win64" $exeName))
}

# The pre-itch preflight on the Hardlight Windows build: always before a push, or on its own with -Preflight.
if ($hl -and $Only -in 'all', 'win' -and ($Preflight -or $Push)) {
    & (Join-Path $PSScriptRoot 'preflight.ps1') -Exe (Join-Path $builds (Join-Path "$dirName-Win64" $exeName))
    if ($LASTEXITCODE -ne 0) { throw "Preflight NO-GO; nothing pushed. See unity/Builds/preflight/report.md" }
}

# Opt-in upload to itch.io: -Push USER/GAME (for example kr0/metr0niks-nettest). Runs after the smoke test, so a build
# that failed it is never pushed. Push to a restricted (draft or password) page; making it public is kr0's call.
# butler reads the key from the BUTLER_API_KEY environment variable or from a one-time `butler login`; this script
# never sees or stores it.
if ($Push) {
    $butler = Join-Path $env:USERPROFILE 'butler\butler.exe'
    if (-not (Test-Path $butler)) { $butler = (Get-Command butler -ErrorAction Stop).Source }
    $version = "$stamp-$sha"
    # Folders, not zips: butler uploads only what changed since the last push.
    $targets = @()
    if ($Only -in 'all', 'win') { $targets += , @((Join-Path $builds "$dirName-Win64"), 'windows') }
    if ($Only -in 'all', 'webgl') { $targets += , @($web, 'html5') }
    foreach ($t in $targets) {
        & $butler push $t[0] "${Push}:$($t[1])" --userversion $version
        if ($LASTEXITCODE -ne 0) { throw "butler push of the $($t[1]) build failed (exit $LASTEXITCODE)" }
    }
    Write-Host "Pushed $version to $Push. Mark the html5 upload 'This file will be played in the browser' on the itch.io page once."
}
