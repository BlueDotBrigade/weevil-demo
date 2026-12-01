<#
.SYNOPSIS
	Packs BlueDotBrigade.Weevil.Common from a Weevil clone into the demo's local package folder.

.DESCRIPTION
	Weevil 3.0 is not on NuGet until it is released (BlueDotBrigade/weevil#1412), so the demo builds against a
	package packed from Weevil's source. nuget.config takes BlueDotBrigade.Weevil.Common from `packages/`,
	which Git ignores. When the package is on NuGet, this script and the local folder are deleted.

.PARAMETER WeevilPath
	The Weevil clone. By default, a `weevil` folder beside this repository.

.EXAMPLE
	git clone https://github.com/BlueDotBrigade/weevil ../weevil
	./Scripts/Pack-Weevil.ps1
#>
[CmdletBinding()]
param(
	[string] $WeevilPath = (Join-Path $PSScriptRoot '..' '..' 'weevil')
)

$ErrorActionPreference = 'Stop'

$version = '3.0.0-preview.1'
$packageId = 'BlueDotBrigade.Weevil.Common'
$repositoryRoot = Split-Path $PSScriptRoot -Parent
$outputPath = Join-Path $repositoryRoot 'packages'
$projectPath = Join-Path $WeevilPath 'Src' $packageId

if (-not (Test-Path $projectPath)) {
	throw "Weevil's $packageId project was not found: $projectPath. Clone https://github.com/BlueDotBrigade/weevil, then pass its folder with -WeevilPath."
}

dotnet pack $projectPath -c Release -p:Version=$version -o $outputPath
if ($LASTEXITCODE -ne 0) {
	throw "dotnet pack failed with exit code $LASTEXITCODE."
}

# NuGet keeps the first package it restores for a version. Remove that copy, so the next restore takes the package just packed.
$globalPackages = (dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
$cachedPackage = Join-Path $globalPackages.Trim() $packageId.ToLowerInvariant() $version
if (Test-Path $cachedPackage) {
	Remove-Item $cachedPackage -Recurse -Force
}

Write-Host "Packed $packageId $version into $outputPath"
