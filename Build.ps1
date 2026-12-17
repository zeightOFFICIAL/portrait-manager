# Build the Windows and Wine distributions in cicd\release by default.
[CmdletBinding()]
param([string]$OutputDirectory)

& (Join-Path $PSScriptRoot 'cicd\release.ps1') @PSBoundParameters
