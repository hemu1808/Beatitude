[CmdletBinding()]
param(
    [ValidateSet('Tests','Android','iOS')][string]$Target = 'Tests',
    [string]$Editor,
    [switch]$PortableOnly,
    [switch]$RequireNode
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $version = ((Get-Content ProjectSettings/ProjectVersion.txt -First 1) -split ': ')[1]
    if (!$Editor) { $Editor = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe" }
    $sdk = if ($env:OS -eq 'Windows_NT') { Join-Path (Split-Path -Parent $Editor) 'Data/DotNetSdk/dotnet.exe' }
    if (!$sdk -or !(Test-Path -LiteralPath $sdk)) { $sdk = (Get-Command dotnet).Source }

    $ids = @{}
    foreach ($asset in Get-ChildItem Assets -Recurse -Force) {
        if ($asset.Name.StartsWith('.')) { continue }
        if ($asset.Extension -ne '.meta') {
            if (!(Test-Path -LiteralPath ($asset.FullName + '.meta'))) { throw "Missing meta for $asset" }
            continue
        }
        if (!(Test-Path -LiteralPath ($asset.FullName -replace '\.meta$',''))) { throw "Orphaned $asset" }
        $guid = (Select-String -LiteralPath $asset.FullName -Pattern '^guid: ([a-f0-9]{32})$').Matches.Groups[1].Value
        if (!$guid -or $ids.ContainsKey($guid)) { throw "Invalid or duplicate GUID for $asset" }
        $ids[$guid] = $asset.Name
    }
    $folder = 'Assets/_Project/Resources/Sanctuary'
    [xml]$tree = Get-Content "$folder/Sanctuary.uxml" -Raw -Encoding UTF8
    $names = @($tree.SelectNodes('//*[@name]') | ForEach-Object { $_.GetAttribute('name') })
    $views = 'SanctuaryView', 'ChallengePanel', 'JourneyAtlas', 'OnlinePanel', 'IslandMusicBox', 'RunReview', 'PracticePanel', 'TiltPreview', 'RunPresenter', 'SteeringPanel', 'JourneyLanguage'
    $view = ($views | ForEach-Object { Get-Content -LiteralPath "Assets/_Project/Scripts/UI/$_.cs" -Raw }) -join [Environment]::NewLine
    $bindings = [regex]::Matches($view, '\.Q(?:<\w+>)?\("([^"]+)"\)')
    foreach ($binding in $bindings) {
        $key = $binding.Groups[1].Value
        if (@($names | Where-Object { $_ -ceq $key }).Count -ne 1) { throw "Missing or duplicate UI element $key" }
    }
    Write-Output "Checked $($ids.Count) GUIDs and $($bindings.Count) literal UI references."
    & $sdk test .github/build/tests/Beatitude.Core.Tests.csproj -c Release -p:TreatWarningsAsErrors=true
    if ($LASTEXITCODE -ne 0) { throw 'Portable tests failed.' }
    $preview = 'Tools/ScorePreview/ScorePreview.csproj'
    & $sdk run --project $preview -c Release -- artifacts/Beatitude.wav
    if ($LASTEXITCODE -ne 0) { throw 'Journey sound render failed.' }
    & $sdk run --project $preview -c Release --no-build -- artifacts/FinaleMusic.wav --finales
    if ($LASTEXITCODE -ne 0) { throw 'Finale music render failed.' }
    & $sdk run --project $preview -c Release --no-build -- artifacts/Effects.wav --effects
    if ($LASTEXITCODE -ne 0) { throw 'Isolated effects render failed.' }
    & $sdk run --project Tools/MazePreview/MazePreview.csproj -c Release -- artifacts/Beatitude.html
    if ($LASTEXITCODE -ne 0) { throw 'Offline maze export failed.' }
    & $sdk run --project Tools/MazePreview/MazePreview.csproj -c Release --no-build -- artifacts/HangingGarden.html --gardens
    if ($LASTEXITCODE -ne 0) { throw 'Hanging Garden chapter export failed.' }
    & $sdk run --project Tools/MazePreview/MazePreview.csproj -c Release --no-build -- artifacts/Finales.html --finales
    if ($LASTEXITCODE -ne 0) { throw 'Chapter finale export failed.' }
    if (Get-Command node -ErrorAction SilentlyContinue) {
        & node --check Tools/MazePreview/board.js
        if ($LASTEXITCODE -ne 0) { throw 'Invalid maze viewer script.' }
        & node --test Tools/MazePreview/preview.test.mjs Tools/audio-quality.test.mjs Server/server.test.mjs
        if ($LASTEXITCODE -ne 0) { throw 'Maze preview, audio analyzer or server tests failed.' }
        & node Tools/audio-quality.mjs artifacts
        if ($LASTEXITCODE -ne 0) { throw 'Audio quality failed. See artifacts/AudioQuality.md.' }
    }
    elseif ($RequireNode) { throw 'The full checks require Node.js 22 or later.' }
    else { Write-Warning 'Node.js was not found. Skipped walkthrough tests, WAV analysis and race service tests.' }
    if ($PortableOnly) { return }
    if (!(Test-Path -LiteralPath $Editor)) { throw "Missing Unity $version at $Editor" }
    $logs = Join-Path $root ('artifacts/validation-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
    New-Item -ItemType Directory -Path $logs | Out-Null
    function Invoke-BeatitudeEditor([string]$StepName, [string]$Options) {
        $log = Join-Path $logs "$StepName.log"
        $arguments = "-batchmode -projectPath `"$root`" -logFile `"$log`" $Options"
        $process = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
        if ($process.ExitCode -ne 0) { throw "Unity $StepName failed ($($process.ExitCode)). See $log" }
    }
    foreach ($mode in 'EditMode','PlayMode') {
        $report = Join-Path $logs "$mode.xml"
        Invoke-BeatitudeEditor $mode "-runTests -testPlatform $mode -assemblyNames Beatitude.Tests.$mode -testResults `"$report`""
        [xml]$result = Get-Content -LiteralPath $report -Raw
        $run = $result.DocumentElement
        if ($run.result -ne 'Passed' -or [int]$run.passed -lt 1 -or [int]$run.failed -ne 0) { throw "Check $report" }
        Write-Output "$mode passed $($run.passed) tests."
    }
    if ($Target -ne 'Tests') {
        Invoke-BeatitudeEditor $Target "-quit -buildTarget $Target -executeMethod Beatitude.EditorTools.BeatitudeProjectSetup.BuildDevelopmentPlayer"
    }
    Write-Output "Unity validation logs saved under $logs"
}
finally { Pop-Location }
