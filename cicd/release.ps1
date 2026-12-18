# Builds Release and packs the files a user needs into
#   cicd\release\zeight_portrait_manager_<version>.zip     (1.5.1 -> zeight_portrait_manager_1_5_1.zip)
#       with distribution\windows\README.md as its README.md
#   cicd\release\zeight_portrait_manager_<version>_linux.zip   (Wine config)
#       with distribution\linux\README.md as its README.md
# The version comes from AssemblyVersion in properties\AssemblyInfo.cs. The folder is git-ignored.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File Build.ps1
#
# Each ZIP must work on its own once extracted, so the script stops when:
# - a README links to anything but a web address or one of its own headings,
# - the Linux README and LINUX.md differ from "## Get started" on,
# - a DLL from lib\ is not embedded in the exe,
# - a ZIP holds any file but the listed ones, or a config is wrong for its system,
# - the Windows ZIP, extracted to an empty folder, does not open its window (-SkipLaunch skips this).
[CmdletBinding()]
param(
    [string]$OutputDirectory,
    [switch]$SkipLaunch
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
$linuxGuide = Join-Path $PSScriptRoot 'distribution\linux\README.md'
foreach ($source in @($files.Values) + $windowsGuide + $linuxGuide) {
    if (-not (Test-Path $source -PathType Leaf)) { throw "Missing from the build: $source" }
}

# The READMEs are read inside the extracted ZIP, where a link to another file of the repository leads nowhere.
foreach ($guide in $windowsGuide, $linuxGuide) {
    $text = [IO.File]::ReadAllText($guide)
    $anchors = [regex]::Matches($text, '(?m)^#{1,6} +(.+)$') |
        ForEach-Object { '#' + ($_.Groups[1].Value.Trim().ToLowerInvariant() -replace '[^\w\- ]', '' -replace ' ', '-') }
    foreach ($link in [regex]::Matches($text, '\]\(([^)\s]+)\)')) {
        $target = $link.Groups[1].Value
        if ($target -notmatch '^https?://' -and $anchors -notcontains $target) {
            throw "$guide links to '$target', which the ZIP does not contain. Use a web address or a heading of the same file."
        }
    }
}
# LINUX.md (the repository's copy) and the Linux README differ only in their opening.
$body = { param($path) $t = [IO.File]::ReadAllText($path) -replace "`r`n", "`n"; $t.Substring([Math]::Max(0, $t.IndexOf("`n## Get started"))) }
if ((& $body (Join-Path $root 'LINUX.md')) -ne (& $body $linuxGuide)) {
    throw "LINUX.md and $linuxGuide differ after their opening. Make the same change in both."
}

# The exe carries its libraries (Costura), so the ZIPs need no DLL beside it.
$embedded = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($files['Portrait Manager.exe'])).GetManifestResourceNames()
foreach ($dll in @(Get-ChildItem (Join-Path $root 'lib') -Filter '*.dll') + [pscustomobject]@{ Name = 'Costura.dll' }) {
    if ($embedded -notcontains ('costura.' + $dll.Name.ToLowerInvariant() + '.compressed')) {
        throw "$($dll.Name) is not embedded in the exe, so the app would not start without it beside the exe."
    }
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

    # What was written is read back: exactly the listed files, and the config of this system.
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $expected = @(@('README.md') + @($files.Keys) | ForEach-Object { "$name/$_" } | Sort-Object)
        $actual = @($archive.Entries | ForEach-Object FullName | Sort-Object)
        if (Compare-Object $expected $actual) { throw "$zip holds $($actual -join ', ') instead of $($expected -join ', ')." }
        $config = New-Object System.Xml.XmlDocument
        $stream = $archive.GetEntry("$name/Portrait Manager.exe.config").Open()
        try { $config.Load($stream) } finally { $stream.Dispose() }
        $hasDpi = $null -ne $config.DocumentElement.SelectSingleNode("*[name()='System.Windows.Forms.ApplicationConfigurationSection']")
        if ($hasDpi -eq $linux) { throw "The config in $zip is not the one for $(if ($linux) { 'Wine' } else { 'Windows' })." }
    }
    finally { $archive.Dispose() }
    Write-Host ('{0} ({1:N1} MB)' -f $zip, ((Get-Item $zip).Length / 1MB))
    if (-not $linux) { $windowsZip = $zip }
}

# The Windows ZIP is started from an empty folder, as a user would. It runs for a few seconds and is
# closed; the settings folder that start creates is removed again. The Linux ZIP holds the same exe
# and needs Wine, so it is not started here.
if (-not $SkipLaunch) {
    $trial = Join-Path ([IO.Path]::GetTempPath()) ('PortraitManager_ReleaseCheck_' + [guid]::NewGuid().ToString('N'))
    $settingsRoot = Join-Path $env:LOCALAPPDATA 'zeight'
    $hadRoot = Test-Path $settingsRoot
    $known = @(Get-ChildItem $settingsRoot -Directory -ErrorAction SilentlyContinue | ForEach-Object FullName)
    [IO.Compression.ZipFile]::ExtractToDirectory($windowsZip, $trial)
    $process = Start-Process (Join-Path $trial "$name\Portrait Manager.exe") -PassThru
    try {
        $deadline = (Get-Date).AddSeconds(30)
        while (-not $process.HasExited -and $process.MainWindowHandle -eq [IntPtr]::Zero -and (Get-Date) -lt $deadline) {
            Start-Sleep -Milliseconds 250
            $process.Refresh()
        }
        if ($process.HasExited) { throw "The app from $windowsZip closed by itself on start (exit code $($process.ExitCode))." }
        if ($process.MainWindowHandle -eq [IntPtr]::Zero) { throw "The app from $windowsZip showed no window within 30 seconds." }
        Start-Sleep -Seconds 2
        $process.Refresh()
        if ($process.HasExited -or -not $process.Responding) { throw "The app from $windowsZip stopped responding after it opened." }
        Write-Host "Started the Windows ZIP from an empty folder: OK"
    }
    finally {
        if (-not $process.HasExited) {
            [void]$process.CloseMainWindow()
            if (-not $process.WaitForExit(10000)) { $process.Kill() }
        }
        if ($hadRoot) {
            Get-ChildItem $settingsRoot -Directory -ErrorAction SilentlyContinue |
                Where-Object { $known -notcontains $_.FullName } | Remove-Item -Recurse -Force
        }
        else { Remove-Item $settingsRoot -Recurse -Force -ErrorAction SilentlyContinue }
        Remove-Item $trial -Recurse -Force -ErrorAction SilentlyContinue
    }
}
