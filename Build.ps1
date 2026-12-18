# Build the Windows and Wine distributions in cicd\release by default.
[CmdletBinding()]
param([string]$OutputDirectory, [switch]$SkipLaunch)

& (Join-Path $PSScriptRoot 'cicd\release.ps1') @PSBoundParameters
