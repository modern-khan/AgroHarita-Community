# Integration test for a fresh, disposable Windows test machine.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Archive,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{40}$')][string]$Revision
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$os = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
$framework = Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -Name Release
Write-Host "Windows $($os.ProductName) build $($os.CurrentBuild), .NET Framework $framework"
if ($framework -lt 528040 -or ![Environment]::Is64BitOperatingSystem) { throw 'Windows x64 and .NET 4.8 required' }
$dest = Join-Path ([IO.Path]::GetTempPath()) ('Tarım denemesi Çığ ' + [guid]::NewGuid().ToString('N'))
Expand-Archive -LiteralPath $Archive -DestinationPath $dest
$folder = Join-Path $dest 'AgroHaritaAnkara'
$exe = Join-Path $folder 'AgroHaritaAnkara.exe'
$source = Get-Content -Raw -LiteralPath (Join-Path $folder 'SOURCE.txt')
if (!$source.Contains("Corresponding source commit: $Revision")) { throw 'Wrong source revision' }
if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -ne '0.9.0-beta.1') { throw 'Wrong version' }
if (!(Test-Path -LiteralPath (Join-Path $folder 'demo-data/SYNTHETIC'))) { throw 'Missing synthetic marker' }
if (Test-Path -LiteralPath (Join-Path $folder 'data')) { throw 'Unexpected data folder' }

function Test-PortableLauncher {
    param([string]$Launcher,[string]$Title,[string]$DataDirectory)
    $previous = $env:AGROHARITA_DATA
    $env:AGROHARITA_DATA = $DataDirectory
    $app = $null
    try {
        & (Join-Path $folder $Launcher)
        if ($LASTEXITCODE -ne 0) { throw "Launch failed for $Launcher" }
        $timer = [Diagnostics.Stopwatch]::StartNew()
        do {
            Start-Sleep -Milliseconds 350
            $app = Get-Process -Name AgroHaritaAnkara -ErrorAction SilentlyContinue |
                Where-Object { $_.Path -eq $exe } | Select-Object -First 1
            if ($app -and $app.MainWindowTitle -like $Title -and $app.Responding) {
                Start-Sleep -Milliseconds 1800
                $app.Refresh()
                if (!$app.HasExited -and $app.Responding -and $app.MainWindowTitle -like $Title) {
                    Write-Host "PASS $Launcher | $($app.MainWindowTitle) | $($timer.ElapsedMilliseconds) ms"
                    return
                }
            }
        } while ($timer.Elapsed.TotalSeconds -lt 35)
        if ($app) { Write-Host "Observed title: $($app.MainWindowTitle)" }
        throw "No responsive window matching '$Title' for $Launcher"
    } finally {
        $env:AGROHARITA_DATA = $previous
        if ($app -and !$app.HasExited -and $app.Path -eq $exe) {
            $null = $app.CloseMainWindow()
            if (!$app.WaitForExit(5000)) { $app.Kill(); $app.WaitForExit() }
        }
    }
}

# No machine-local data, developer environment variables or existing installation needed.
Test-PortableLauncher 'Baslat.bat' 'AgroHarita v0.9.0-beta.1' ''
Test-PortableLauncher 'Demo.bat' 'AgroHarita Ankara*v0.9.0-beta.1*DEMO*' (Join-Path $dest 'missing')
Test-PortableLauncher 'AcikVeri.bat' 'AgroHarita Ankara*v0.9.0-beta.1*İl geneli*Açık veri*' (Join-Path $folder 'demo-data')
Test-PortableLauncher 'Ankara.bat' 'AgroHarita Ankara açılamadı' (Join-Path $folder 'demo-data')
Write-Host 'PASS: source identity, version, Turkish path, chooser, full Ankara, demo and rejection of synthetic provincial data.'
