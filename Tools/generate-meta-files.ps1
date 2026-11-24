# Generates missing Unity .meta files for everything under Assets/ (files and folders).
# GUIDs are deterministic (MD5 of the project-relative path) so re-running is idempotent,
# and existing .meta files are never modified.
param([string]$ProjectRoot = 'D:\repos\Beatitude')

$ErrorActionPreference = 'Stop'
$assets = Join-Path $ProjectRoot 'Assets'
$md5 = [System.Security.Cryptography.MD5]::Create()
$utf8 = New-Object System.Text.UTF8Encoding($false)
$created = 0

function New-Guid32([string]$rel) {
    $bytes = $md5.ComputeHash([Text.Encoding]::UTF8.GetBytes("beatitude:" + $rel.ToLowerInvariant()))
    -join ($bytes | ForEach-Object { $_.ToString('x2') })
}

function Get-MetaBody([System.IO.FileSystemInfo]$item, [string]$guid) {
    $head = "fileFormatVersion: 2`nguid: $guid`n"
    if ($item.PSIsContainer) {
        return $head + "folderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
    }
    switch ($item.Extension.ToLowerInvariant()) {
        '.cs' {
            return $head + "MonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
        }
        '.asmdef' {
            return $head + "AssemblyDefinitionImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
        }
        { $_ -in '.md', '.txt', '.json', '.xml', '.yaml', '.yml', '.csv' } {
            return $head + "TextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
        }
        default {
            return $head + "DefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
        }
    }
}

Get-ChildItem $assets -Recurse -Force | Where-Object {
    # Unity ignores dot-files/folders and anything ending in '~'; skip existing metas
    $_.Name -notlike '.*' -and $_.Name -notlike '*~' -and $_.Extension -ne '.meta' -and
    $_.FullName.Substring($assets.Length) -notmatch '[\\/]\.'
} | ForEach-Object {
    $metaPath = $_.FullName + '.meta'
    if (-not (Test-Path -LiteralPath $metaPath)) {
        $rel = 'Assets' + $_.FullName.Substring($assets.Length).Replace('\', '/')
        [IO.File]::WriteAllText($metaPath, (Get-MetaBody $_ (New-Guid32 $rel)), $utf8)
        $script:created++
    }
}

"Created $created .meta file(s)"
