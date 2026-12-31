#Requires -Version 7.0
<#
.SYNOPSIS
Packages a finished Windows x64 Unity build for distribution.

.EXAMPLE
pwsh -File .\Tools\Package-WindowsRelease.ps1 `
  -BuildFolder "C:\Builds\The Last Stand" `
  -OutputZip "C:\Releases\The Last Stand.zip"
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$BuildFolder,

    [Parameter(Mandatory)]
    [string]$OutputZip,

    [string]$SourceRevision = (git -C $PSScriptRoot rev-parse HEAD)
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$buildFull = (Resolve-Path -LiteralPath $BuildFolder).ProviderPath.TrimEnd('\', '/')
$outputFull = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputZip)
if ($outputFull.StartsWith($buildFull + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Output zip must be outside the build folder."
}
if ([IO.Path]::GetExtension($outputFull) -ine ".zip" -or (Test-Path -LiteralPath $outputFull)) {
    throw "Use a new .zip file for the output."
}
if ($SourceRevision -notmatch '^[0-9a-f]{40}$') {
    throw "Supply the full commit hash for the build."
}

$title = "The Last Stand"
foreach ($item in @("$title.exe", "$($title)_Data/globalgamemanagers", "UnityPlayer.dll")) {
    if (-not (Test-Path -LiteralPath (Join-Path $buildFull $item) -PathType Leaf)) {
        throw "Missing player file $item."
    }
}

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$playerReadme = Join-Path $repoRoot "Distribution\README-Windows.txt"
$creditsFile = Join-Path $repoRoot "CREDITS.md"
$licenseFile = Join-Path $repoRoot "LICENSE"

foreach ($requiredFile in @($playerReadme, $creditsFile, $licenseFile)) {
    if (-not (Test-Path -LiteralPath $requiredFile -PathType Leaf)) {
        throw "Required repository file not found: $requiredFile"
    }
}

$readme = Get-Content -LiteralPath $playerReadme -Raw
$sourceUrl = "https://github.com/jorgebaptista/game-the-last-stand/tree/$SourceRevision"
$readme = $readme.Replace("{{SOURCE_URL}}", $sourceUrl)
$files = Get-ChildItem -LiteralPath $buildFull -Recurse -Force
foreach ($file in $files) {
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint -or
        $file.Name -like "*DoNotShip*" -or $file.Name -like "*BackUpThisFolder*" -or
        (!$file.PSIsContainer -and $file.DirectoryName -eq $buildFull -and $file.Name -in @("README.txt", "LICENSE", "CREDITS.md"))) {
        throw "Use a clean player build. Unexpected entry $($file.FullName)"
    }
}

[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outputFull)) | Out-Null
$tempZip = "$outputFull.$([guid]::NewGuid().ToString('N')).tmp"
$zip = [IO.Compression.ZipFile]::Open($tempZip, [IO.Compression.ZipArchiveMode]::Create)
try {
    try {
        foreach ($file in $files) {
            if ($file.PSIsContainer) { continue }
            $name = [IO.Path]::GetRelativePath($buildFull, $file.FullName).Replace('\', '/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, "$title/$name") | Out-Null
        }
        foreach ($doc in @($creditsFile, $licenseFile)) {
            $name = [IO.Path]::GetFileName($doc)
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $doc, "$title/$name") | Out-Null
        }
        $writer = [IO.StreamWriter]::new($zip.CreateEntry("$title/README.txt").Open())
        try { $writer.Write($readme) } finally { $writer.Dispose() }
    }
    finally { $zip.Dispose() }
    [IO.File]::Move($tempZip, $outputFull)
    Write-Output "Created $outputFull"
}
finally {
    if (Test-Path -LiteralPath $tempZip) { Remove-Item -LiteralPath $tempZip }
}
