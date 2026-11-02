# Builds the Metr0niks two-player net test for people without the Unity Editor.
#   powershell -File tools/playtest/build.ps1              # Windows zip and WebGL folder
#   powershell -File tools/playtest/build.ps1 -Only win    # just Windows
#   powershell -File tools/playtest/build.ps1 -SmokeTest   # also run two copies here and check they connect
# Close the Editor on this project first (batch mode needs the project lock), or run it from a second worktree.
# Output goes to unity/Builds/ (git-ignored). Nothing is uploaded: sharing a link is a separate, deliberate step.
param(
    [ValidateSet('all', 'win', 'webgl')] [string]$Only = 'all',
    [string]$Unity = 'F:\Unity\Installs\6000.6.5f1\Editor\Unity.exe',
    [switch]$SmokeTest
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$project = Join-Path $repo 'unity'
$builds = Join-Path $project 'Builds'
$stamp = Get-Date -Format 'yyyyMMdd-HHmm'
$sha = (git -C $repo rev-parse --short HEAD).Trim()
New-Item -ItemType Directory -Force $builds | Out-Null

function Invoke-UnityBuild($method, $out) {
    $log = Join-Path $builds "build-$method-$stamp.log"
    Write-Host "Building $method -> $out (log: $log)"
    $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList @(
        '-batchmode', '-quit', '-projectPath', "`"$project`"", '-logFile', "`"$log`"",
        '-executeMethod', "NetPoc.EditorTools.NetPocBuild.$method", '-buildOutput', "`"$out`"")
    if ($p.ExitCode -ne 0) { throw "Unity build $method failed (exit $($p.ExitCode)); see $log" }
    Select-String -Path $log -Pattern 'NETPOC build' | ForEach-Object { Write-Host $_.Line }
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
    $win = Join-Path $builds 'NetPoc-Win64'
    if (Test-Path $win) { Remove-Item -Recurse -Force $win }
    Invoke-UnityBuild 'Windows' $win
    # Debug symbols and the burst debug folder are for us, not testers.
    Get-ChildItem $win -Directory -Filter '*DontShip*' | Remove-Item -Recurse -Force
    Copy-Item (Join-Path $PSScriptRoot 'TESTERS.md') (Join-Path $win 'READ ME FIRST.txt')
    $zip = Join-Path $builds "Metr0niks-NetTest-win64-$stamp-$sha.zip"
    New-Zip $win $zip
    Write-Host ("Windows zip: {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))
}

if ($Only -in 'all', 'webgl') {
    $web = Join-Path $builds 'NetPoc-WebGL'
    if (Test-Path $web) { Remove-Item -Recurse -Force $web }
    Invoke-UnityBuild 'WebGL' $web
    $zip = Join-Path $builds "Metr0niks-NetTest-webgl-$stamp-$sha.zip"
    New-Zip $web $zip
    Write-Host ("WebGL zip (upload as an itch.io HTML5 game, or serve the folder): {0} ({1:N0} MB)" -f $zip, ((Get-Item $zip).Length / 1MB))
}

if ($SmokeTest) {
    & (Join-Path $PSScriptRoot 'smoke.ps1') -Exe (Join-Path $builds 'NetPoc-Win64\Metr0niks-NetPoc.exe')
}
