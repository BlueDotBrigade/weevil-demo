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
	[string] $WeevilPath = [IO.Path]::Combine($PSScriptRoot, '..', '..', 'weevil')
)

# Runs in Windows PowerShell 5.1 and in PowerShell 7, so paths are combined with .NET rather than Join-Path's three-part form.
$ErrorActionPreference = 'Stop'

$packageId = 'BlueDotBrigade.Weevil.Common'
$repositoryRoot = Split-Path $PSScriptRoot -Parent

# The version the demo builds against is set once, in Directory.Build.props.
$buildProps = [xml](Get-Content ([IO.Path]::Combine($repositoryRoot, 'Directory.Build.props')) -Raw)
$version = @($buildProps.Project.PropertyGroup.WeevilVersion | Where-Object { $_ })[0]
if (-not $version) {
	throw 'WeevilVersion was not found in Directory.Build.props.'
}
$outputPath = Join-Path $repositoryRoot 'packages'
$projectPath = [IO.Path]::Combine($WeevilPath, 'Src', $packageId)

if (-not (Test-Path $projectPath)) {
	throw "Weevil's $packageId project was not found: $projectPath. Clone https://github.com/BlueDotBrigade/weevil, then pass its folder with -WeevilPath."
}

dotnet pack $projectPath -c Release -p:Version=$version -o $outputPath
if ($LASTEXITCODE -ne 0) {
	throw "dotnet pack failed with exit code $LASTEXITCODE."
}

# NuGet keeps the first package it restores for a version. Remove that copy, so the next restore takes the package just packed.
# nuget.config gives the demo its own cache, so this never touches another clone's copy.
Push-Location $repositoryRoot
try {
	$globalPackages = (dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
}
finally {
	Pop-Location
}
$cachedPackage = [IO.Path]::Combine($globalPackages.Trim(), $packageId.ToLowerInvariant(), $version)
if (Test-Path $cachedPackage) {
	Remove-Item $cachedPackage -Recurse -Force
}

Write-Host "Packed $packageId $version into $outputPath"
