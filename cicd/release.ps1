# Builds Release and packs the files a user needs into
#   cicd\release\zeight_portrait_manager_<version>.zip     (1.5.1 -> zeight_portrait_manager_1_5_1.zip)
#   cicd\release\zeight_portrait_manager_<version>_linux.zip   (Wine config and Linux README)
# The version comes from AssemblyVersion in properties\AssemblyInfo.cs. The folder is git-ignored.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File Build.ps1
[CmdletBinding()]
param(
    [string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
# $PSScriptRoot is still empty while Windows PowerShell 5.1 evaluates parameter defaults.
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $PSScriptRoot 'release' }
$root = Split-Path $PSScriptRoot -Parent

# The newest Visual Studio with MSBuild; an older one on the PATH may not build the project.
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) { throw 'Visual Studio or its Build Tools are not installed (vswhere.exe not found).' }
$msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild was not found. Install the .NET desktop build tools.' }

Write-Host "Building with $msbuild"
& $msbuild (Join-Path $root 'ZeightPortraitManager.sln') -restore -t:Rebuild -p:Configuration=Release '-p:Platform=Any CPU' -v:minimal -nologo
if ($LASTEXITCODE -ne 0) { throw "The build failed (exit code $LASTEXITCODE)." }

$bin = Join-Path $root 'bin\Release'
$version = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $bin 'Portrait Manager.exe')).Version
$parts = if ($version.Revision -gt 0) { 4 } else { 3 }
$name = 'zeight_portrait_manager_' + $version.ToString($parts).Replace('.', '_')

# Listed one by one, so a missing file stops the release and a stray one never ships. The lib\ DLLs
# are embedded in the exe; de\ and ru\ are the translations.
$files = [ordered]@{
    'Portrait Manager.exe'                 = Join-Path $bin 'Portrait Manager.exe'
    'Portrait Manager.exe.config'          = Join-Path $bin 'Portrait Manager.exe.config'
    'de/Portrait Manager.resources.dll'    = Join-Path $bin 'de\Portrait Manager.resources.dll'
    'ru/Portrait Manager.resources.dll'    = Join-Path $bin 'ru\Portrait Manager.resources.dll'
    'LICENSE'                              = Join-Path $root 'LICENSE'
}
$windowsGuide = Join-Path $PSScriptRoot 'distribution\windows\README.md'
$linuxGuide = Join-Path $root 'LINUX.md'
foreach ($source in @($files.Values) + $windowsGuide + $linuxGuide) {
    if (-not (Test-Path $source -PathType Leaf)) { throw "Missing from the build: $source" }
}

# Wine's .NET does not know the section that turns on per-monitor DPI and refuses to start the app
# with it, while Windows refuses a config that declares the section. So Linux gets a copy without it.
$linuxConfig = New-Object System.Xml.XmlDocument
$linuxConfig.Load($files['Portrait Manager.exe.config'])
$section = $linuxConfig.DocumentElement.SelectSingleNode("*[name()='System.Windows.Forms.ApplicationConfigurationSection']")
if (-not $section) { throw 'The DPI section is missing from the .config: Windows needs it.' }
[void]$section.ParentNode.RemoveChild($section)

New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
$output = (Resolve-Path $OutputDirectory).ProviderPath

# Compress-Archive in Windows PowerShell writes "\" into entry names, which unpacks wrongly on
# Linux and Steam Deck, so the entries are added by hand.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
foreach ($linux in $false, $true) {
    $zip = Join-Path $output ($name + $(if ($linux) { '_linux' }) + '.zip')
    if (Test-Path $zip) { Remove-Item $zip -Force }
    $archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
    try {
        $guide = if ($linux) { $linuxGuide } else { $windowsGuide }
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $guide, "$name/README.md", 'Optimal')
        foreach ($entry in $files.GetEnumerator()) {
            $entryName = "$name/$($entry.Key)"
            if ($linux -and $entry.Key -eq 'Portrait Manager.exe.config') {
                $stream = $archive.CreateEntry($entryName, 'Optimal').Open()
                try { $linuxConfig.Save($stream) } finally { $stream.Dispose() }
            }
            else { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $entry.Value, $entryName, 'Optimal') }
        }
    }
    finally { $archive.Dispose() }
    Write-Host ('{0} ({1:N1} MB)' -f $zip, ((Get-Item $zip).Length / 1MB))
}
