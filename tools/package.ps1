# Run from a source checkout on Windows with .NET Framework 4.8.
[CmdletBinding()]
param()
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $root 'bin'
$dist = Join-Path $root 'dist'
$stage = Join-Path $dist ('stage-' + [Guid]::NewGuid().ToString('N'))
$bundle = Join-Path $stage 'AgroHaritaAnkara'
$zip = Join-Path $dist 'AgroHaritaAnkara-Windows-x64.zip'
$sourceZip = Join-Path $dist 'AgroHarita-Source.zip'
$commit = (git -C $root rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $commit -notmatch '^[a-f0-9]{40}$') { throw 'A Git checkout is required for packaging.' }
if (git -C $root status --porcelain) { throw 'Commit or stash local changes before release packaging.' }
$previousData = $env:AGROHARITA_DATA
$previousCatalog = $env:AGROHARITA_DEFAULT_CATALOG

# Rebuild and test before packaging. Never archive bin or a user's data directory.
& (Join-Path $root 'test.bat')
if ($LASTEXITCODE -ne 0) { throw 'Build or regression tests failed.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
New-Item -ItemType Directory -Path (Join-Path $bundle 'assets') -Force | Out-Null
try {
    $env:AGROHARITA_DATA = $null
    $env:AGROHARITA_DEFAULT_CATALOG = '1'
    foreach ($name in 'AgroHaritaAnkara.exe', 'crops_tr.json', 'assets/agroharita.ico') {
        Copy-Item -LiteralPath (Join-Path $bin $name) -Destination (Join-Path $bundle $name)
    }
    Copy-Item -LiteralPath (Join-Path $root 'docs/START.txt') -Destination $bundle
    Copy-Item -LiteralPath (Join-Path $root 'docs/VERI_ERISIMI.md') -Destination $bundle
    Copy-Item -LiteralPath (Join-Path $root 'data/CDLA-Permissive-2.0.txt') -Destination $bundle
    & (Join-Path $bin 'OpenData.exe') (Join-Path $root 'open-data') (Join-Path $bundle 'ankara-data')
    if ($LASTEXITCODE -ne 0) { throw 'Open data verification failed.' }
    foreach ($name in 'PRIVACY.md','SECURITY.md','NOTICE.md','CHANGELOG.md','LICENSE','NOTICE') {
        Copy-Item -LiteralPath (Join-Path $root $name) -Destination $bundle
    }
    @"
AgroHarita Community Edition - AGPL-3.0-only
Corresponding source commit: $commit
Get the matching AgroHarita-Source.zip from the same Actions archive or release:
https://github.com/modern-khan/AgroHarita-Community/actions/workflows/windows.yml
https://github.com/modern-khan/AgroHarita-Community/releases
Source revision: https://github.com/modern-khan/AgroHarita-Community/tree/$commit
See LICENSE, NOTICE and NOTICE.md.
"@ | Set-Content -Encoding utf8 (Join-Path $bundle 'SOURCE.txt')
    foreach ($name in 'Demo.bat', 'Ankara.bat', 'Baslat.bat','AcikVeri.bat') {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "portable/$name") -Destination $bundle
    }
    # Generate a fresh synthetic dataset in an isolated directory.
    $generator = Join-Path $bundle 'MakeDemo.exe'
    Copy-Item -LiteralPath (Join-Path $bin 'MakeDemo.exe') -Destination $generator
    & $generator
    if ($LASTEXITCODE -ne 0) { throw 'Synthetic data generation failed.' }
    Remove-Item -LiteralPath $generator
    $tempZip = Join-Path $stage 'portable.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($bundle, $tempZip, [IO.Compression.CompressionLevel]::Optimal, $true)

    # Test the extracted payload with its own app, catalog and data.
    $check = Join-Path $stage 'check'
    [IO.Compression.ZipFile]::ExtractToDirectory($tempZip, $check)
    $extracted = Join-Path $check 'AgroHaritaAnkara'
    $required = @('AgroHaritaAnkara.exe','Demo.bat','Ankara.bat','Baslat.bat','START.txt','PRIVACY.md','SECURITY.md','NOTICE.md','CHANGELOG.md','LICENSE','NOTICE','SOURCE.txt','crops_tr.json','assets/agroharita.ico',
        'demo-data/SYNTHETIC','demo-data/buildings/index.json','demo-data/grids.json','demo-data/boundary.json',
        'demo-data/worldcover2021.bin.gz')
    $required += 'acc','chemistry','climate','dir','frost','incoming','moisture','runoff','terrain','winter' |
        ForEach-Object { "demo-data/$_.bin" }
    $required += 0..6 | ForEach-Object { "demo-data/uydu/$_/0_0.jpg" }
    $required += 'AcikVeri.bat','VERI_ERISIMI.md','CDLA-Permissive-2.0.txt'
    $required += 'ankara-data/terrain.bin','ankara-data/CREDITS.md'
    foreach ($archive in 'ankara.zip','footprints.zip','weather.zip','water.zip') {
        $prefix = if ($archive -eq 'footprints.zip') { 'ankara-data/buildings/' } else { 'ankara-data/' }
        $approved = [IO.Compression.ZipFile]::OpenRead((Join-Path $root "open-data/$archive"))
        try {
            foreach ($entry in $approved.Entries) {
                if ($prefix -eq 'ankara-data/' -and $entry.FullName -eq 'CREDITS.md') { continue }
                $required += $prefix + $entry.FullName
            }
        } finally { $approved.Dispose() }
    }
    $files = Get-ChildItem -LiteralPath $extracted -File -Recurse -Force |
        ForEach-Object { $_.FullName.Substring($extracted.Length + 1).Replace('\','/') }
    if (Compare-Object -ReferenceObject $required -DifferenceObject $files -CaseSensitive) {
        throw 'Unexpected or missing file in the Windows demo.'
    }
    $tester = Join-Path $extracted 'ProductResultsCheck.exe'
    Copy-Item -LiteralPath (Join-Path $bin 'ProductResultsCheck.exe') -Destination $tester
    & $tester --demo
    if ($LASTEXITCODE -ne 0) { throw 'The extracted Windows demo failed its regression tests.' }
    $env:AGROHARITA_DATA = Join-Path $extracted 'ankara-data'
    & $tester
    if ($LASTEXITCODE -ne 0) { throw 'Extracted open data failed its regression tests.' }
    Copy-Item -LiteralPath $tempZip -Destination $zip -Force
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    git -C $root archive --format=zip --prefix=AgroHarita-Source/ --output="$sourceZip" "$commit"
    if ($LASTEXITCODE -ne 0) { throw 'Corresponding source archive failed.' }
    $sourceHash = (Get-FileHash -LiteralPath $sourceZip -Algorithm SHA256).Hash.ToLowerInvariant()
    @("$hash  AgroHaritaAnkara-Windows-x64.zip", "$sourceHash  AgroHarita-Source.zip") | Set-Content -Encoding ascii (Join-Path $dist 'SHA256SUMS.txt')
    Write-Host "SHA256: $hash"
} finally {
    $env:AGROHARITA_DATA = $previousData
    $env:AGROHARITA_DEFAULT_CATALOG = $previousCatalog
    # Only this invocation's randomly named staging folder is disposable.
    $resolved = (Resolve-Path -LiteralPath $stage).Path
    if ((Split-Path -Parent $resolved) -eq (Resolve-Path -LiteralPath $dist).Path -and
        (Split-Path -Leaf $resolved) -match '^stage-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
