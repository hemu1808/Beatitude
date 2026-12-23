# Windows supplement to validate-beatitude.ps1. Requires a previously imported checkout.
# Compile the current sources against local Unity references, then run only .NET-compatible tests.
[CmdletBinding()]
param([string]$Editor, [switch]$FullSweep)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $version = ((Get-Content ProjectSettings/ProjectVersion.txt -First 1) -split ': ')[1]
    if (!$Editor) { $Editor = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe" }
    if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) { throw "Provide the Unity $version executable with -Editor." }
    $data = Join-Path (Split-Path -Parent (Resolve-Path -LiteralPath $Editor).Path) 'Data'
    $sdk = Join-Path $data 'DotNetSdk/dotnet.exe'
    if (!(Test-Path -LiteralPath $sdk)) { throw "Missing bundled .NET SDK at $sdk" }
    $sdkVersion = & $sdk --version
    if ($LASTEXITCODE) { throw 'Cannot determine the bundled SDK version.' }
    $compiler = Join-Path $data "DotNetSdk/sdk/$sdkVersion/Roslyn/bincore/csc.dll"
    if (!(Test-Path -LiteralPath $compiler)) { throw "Roslyn compiler missing at $compiler" }

    $cache = Join-Path $root 'Library/ScriptAssemblies'
    $missing = "Import this project in Unity $version to refresh Library or run ./Tools/validate-beatitude.ps1 -PortableOnly."
    if (!(Test-Path -LiteralPath $cache -PathType Container) -or !(Test-Path Library/PackageCache -PathType Container)) {
        throw "Missing Unity package cache. $missing"
    }
    $locked = (Get-Content Packages/packages-lock.json -Raw -Encoding UTF8 | ConvertFrom-Json).dependencies
    function Get-BeatitudePackageFile([string]$Package, [string]$File) {
        foreach ($folder in Get-ChildItem Library/PackageCache -Directory -Filter "$Package@*") {
            $manifest = Get-Content -LiteralPath (Join-Path $folder.FullName 'package.json') -Raw -Encoding UTF8 | ConvertFrom-Json
            $path = Join-Path $folder.FullName $File
            if ($manifest.version -eq $locked.$Package.version -and (Test-Path -LiteralPath $path)) { return $path }
        }
        throw "Missing $Package $($locked.$Package.version). $missing"
    }
    $json = Get-BeatitudePackageFile 'com.unity.nuget.newtonsoft-json' 'Runtime/Newtonsoft.Json.dll'
    $nunit = Get-BeatitudePackageFile 'com.unity.ext.nunit' 'net472/unity-custom/nunit.framework.dll'
    $engine = Join-Path $data 'Managed/UnityEngine'
    $standard = @('NetStandard/ref/2.1.0', 'NetStandard/compat/2.1.0/shims/netfx',
        'NetStandard/compat/2.1.0/shims/netstandard', 'BCLExtensions/TargetingPacks/netstandard2.1/ref')
    $framework = foreach ($dir in $standard) {
        (Get-ChildItem -LiteralPath (Join-Path $data $dir) -Filter '*.dll' -File).FullName
    }
    $modules = (Get-ChildItem -LiteralPath $engine -Filter '*.dll' -File).FullName

    # A nested assembly definition owns its subtree. Recompute membership even if Bee is stale.
    $definitions = @{}
    $folders = @{}
    $sources = @{}
    foreach ($file in Get-ChildItem Assets/_Project -Recurse -Filter '*.asmdef' -File) {
        $definition = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
        $name = $definition.name
        if ($name -notmatch '^Beatitude\.[A-Za-z0-9.]+$') { throw "Unexpected assembly name in $file" }
        $definitions.Add($name, $definition)
        $folders.Add($file.DirectoryName, $name)
        $sources.Add($name, [System.Collections.Generic.List[string]]::new())
    }
    foreach ($file in Get-ChildItem Assets/_Project -Recurse -Filter '*.cs' -File) {
        $folder = $file.Directory
        while ($folder -and !$folders.ContainsKey($folder.FullName)) { $folder = $folder.Parent }
        if (!$folder) { throw "Missing assembly definition for $file" }
        $sources[$folders[$folder.FullName]].Add($file.FullName)
    }

    # A new directory prevents a removed or renamed assembly from satisfying a reference.
    $out = Join-Path $root ('artifacts/managed-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
    New-Item -ItemType Directory -Path $out | Out-Null
    $compiled = @{}
    $building = @{}
    function Build-BeatitudeAssembly([string]$Name) {
        if ($compiled[$Name]) { return }
        if ($building[$Name]) { throw "Circular assembly reference at $Name" }
        $building[$Name] = $true
        $def = $definitions[$Name]
        $refs = @($framework)
        if (!$def.noEngineReferences) { $refs += $modules }
        if (!$def.overrideReferences) { $refs += $json }
        foreach ($precompiled in $def.precompiledReferences) {
            if ($precompiled -ne 'nunit.framework.dll') { throw "Unknown precompiled reference $precompiled" }
            $refs += $nunit
        }
        foreach ($dependency in $def.references) {
            if ($definitions.ContainsKey($dependency)) {
                Build-BeatitudeAssembly $dependency
                $refs += $compiled[$dependency]
            } else {
                if ($dependency -like 'Beatitude.*') { throw "Missing project assembly $dependency" }
                $path = Join-Path $cache "$dependency.dll"
                if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path. $missing" }
                $refs += $path
            }
        }
        $dll = Join-Path $out "$Name.dll"
        $response = Join-Path $out "$Name.rsp"
        # Match the Editor's compiler settings for Inspector-assigned fields and netstandard unification.
        $options = @('-nologo', '-nostdlib+', '-langversion:9.0', '-target:library', '-deterministic+', '-nowarn:0649,1701',
            '-define:UNITY_EDITOR,UNITY_INCLUDE_TESTS,ENABLE_INPUT_SYSTEM', ('-out:"' + $dll + '"'))
        if ($def.allowUnsafeCode) { $options += '-unsafe+' }
        $options += foreach ($ref in $refs) { '-r:"' + $ref + '"' }
        $options += foreach ($source in $sources[$Name]) { '"' + $source + '"' }
        Set-Content -LiteralPath $response -Value $options -Encoding UTF8
        & $sdk $compiler -noconfig "@$response"
        if ($LASTEXITCODE) { throw "Compilation failed for $Name" }
        $compiled[$Name] = $dll
        Write-Output "Compiled $Name ($($sources[$Name].Count) files)"
    }
    foreach ($name in ($definitions.Keys | Sort-Object)) { Build-BeatitudeAssembly $name }

    Write-Output "Compiled $($compiled.Count) assemblies. Running managed fixtures outside the Unity player loop."
    $testOptions = @()
    if ($FullSweep) {
        Write-Output 'Checking direct and collection par on 16,000 boards.'
        $testOptions += '--environment', 'BEATITUDE_FULL_SWEEP=1'
        $traces = New-Item -ItemType Directory -Path "$out/replay"
        $testOptions += '--environment', "BEATITUDE_REPLAY_FIXTURES=$($traces.FullName)"
    }
    & $sdk test .github/build/tests/Beatitude.Core.Tests.csproj @testOptions -c Release --artifacts-path "$out/tests" `
        "-p:BeatitudeManagedDir=$out" "-p:BeatitudeEngineDir=$engine" "-p:BeatitudeJson=$json" `
        --results-directory "$out/results" --logger 'trx;LogFileName=managed.trx'
    if ($LASTEXITCODE) { throw 'Managed tests failed.' }
    [xml]$report = Get-Content -LiteralPath "$out/results/managed.trx" -Raw -Encoding UTF8
    $counts = $report.TestRun.ResultSummary.Counters
    if ([int]$counts.passed -lt 1 -or $counts.passed -ne $counts.total) {
        throw "Expected a complete managed run. Inspect $out/results/managed.trx"
    }
    if ($FullSweep -and (Get-Command node -ErrorAction SilentlyContinue)) {
        & $sdk build Server/Verifier/Verifier.csproj -c Release --artifacts-path "$out/server"
        if ($LASTEXITCODE) { throw 'Could not build the weekly verifier.' }
        $oldPath = $env:PATH
        $oldVerifier = $env:BEATITUDE_VERIFIER
        $oldFixtures = $env:BEATITUDE_REPLAY_FIXTURES
        try {
            $env:PATH = (Split-Path $sdk) + [IO.Path]::PathSeparator + $env:PATH
            $env:BEATITUDE_VERIFIER = (Resolve-Path "$out/server/bin/Verifier/release/Verifier.dll").Path
            $env:BEATITUDE_REPLAY_FIXTURES = $traces.FullName
            & node --test Server/server.test.mjs
            if ($LASTEXITCODE) { throw 'Weekly replay verification failed.' }
        }
        finally {
            $env:PATH = $oldPath
            $env:BEATITUDE_VERIFIER = $oldVerifier
            $env:BEATITUDE_REPLAY_FIXTURES = $oldFixtures
        }
    }
    Write-Output "Verified $($counts.passed) managed tests. Unity EditMode and PlayMode still require the Editor."
}
finally { Pop-Location }
