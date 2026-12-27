param([switch]$Test, [switch]$Package)

$ErrorActionPreference = 'Stop'
$desktop = $PSScriptRoot
$root = Split-Path $desktop -Parent
$src = Join-Path $desktop 'src'
$assets = Join-Path $desktop 'assets'
$dist = Join-Path $desktop 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$engine = Join-Path $root 'engine\upstream-src'

$sources = @(
    (Join-Path $engine 'AppSettings.cs'),
    (Join-Path $engine 'Core.cs'),
    (Join-Path $engine 'GameReader.cs'),
    (Join-Path $engine 'Playback.cs'),
    (Join-Path $engine 'RhythmFingering.cs'),
    (Join-Path $src 'Theme.cs'),
    (Join-Path $src 'Installer.cs'),
    (Join-Path $src 'Program.cs'),
    (Join-Path $src 'CadenceWindow.cs'),
    (Join-Path $src 'AppInfo.cs')
)
$exe = Join-Path $dist 'Cadence.exe'
$args = @(
    '/nologo', '/platform:x64', '/target:winexe', '/optimize+', '/langversion:5', '/codepage:65001',
    '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll', '/reference:System.Web.Extensions.dll',
    ('/win32icon:' + (Join-Path $assets 'Cadence.ico')),
    ('/resource:' + (Join-Path $root 'README.md') + ',Cadence.README.md'),
    ('/resource:' + (Join-Path $root 'LICENSE') + ',Cadence.LICENSE'),
    ('/resource:' + (Join-Path $root 'THIRD_PARTY_NOTICES.md') + ',Cadence.THIRD_PARTY_NOTICES.md'),
    ('/out:' + $exe)
) + $sources
$cscOutput = & $compiler @args 2>&1
if ($LASTEXITCODE -ne 0) {
    $cscOutput | ForEach-Object { Write-Host $_ }
    throw 'Cadence desktop build failed.'
}
Write-Output "Built $exe ($((Get-Item $exe).Length) bytes)"
Copy-Item -LiteralPath $exe -Destination (Join-Path $dist 'Cadence-Setup-1.1.0.exe') -Force

if ($Test) {
    $testDir = Join-Path $dist '_selftest-data'
    if (Test-Path $testDir) { Remove-Item -LiteralPath $testDir -Recurse -Force }
    $old = $env:CADENCE_DATA
    $env:CADENCE_DATA = $testDir
    try {
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = $exe; $psi.Arguments = '--self-test'; $psi.UseShellExecute = $false; $psi.CreateNoWindow = $true
        $psi.RedirectStandardOutput = $true; $psi.RedirectStandardError = $true
        $p = [System.Diagnostics.Process]::Start($psi)
        if (-not $p.WaitForExit(15000)) { try { $p.Kill() } catch { }; throw 'Self-test timed out.' }
        if ($p.ExitCode -ne 0) { throw "Self-test failed with exit $($p.ExitCode)" }
        $report = Get-Content -Raw -Encoding UTF8 (Join-Path $testDir 'self-test.txt')
        Write-Output $report
        if ($report -notmatch 'Cadence self-test: OK') { throw 'Self-test report did not contain OK.' }
    } finally {
        $env:CADENCE_DATA = $old
    }
    Remove-Item -LiteralPath $testDir -Recurse -Force -ErrorAction SilentlyContinue
}

if ($Package) {
    $packDir = Join-Path $dist '_portable'
    if (Test-Path $packDir) { Remove-Item -LiteralPath $packDir -Recurse -Force }
    New-Item -ItemType Directory -Force $packDir | Out-Null
    Copy-Item -LiteralPath $exe -Destination $packDir
    Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination $packDir
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $packDir
    Copy-Item -LiteralPath (Join-Path $root 'THIRD_PARTY_NOTICES.md') -Destination $packDir
    $zip = Join-Path $dist 'Cadence-portable-1.1.0-win-x64.zip'
    Compress-Archive -Path (Join-Path $packDir '*') -DestinationPath $zip -Force
    Remove-Item -LiteralPath $packDir -Recurse -Force
    Write-Output "Packaged $zip"
}
