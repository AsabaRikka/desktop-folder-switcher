$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$cscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $cscPath)) {
    throw "csc.exe not found at $cscPath"
}

$tmpDir = Join-Path $projectRoot '.tmp'
if (-not (Test-Path $tmpDir)) {
    New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null
}

$testExe = Join-Path $tmpDir 'SwitcherTests.exe'
$srcDir = Join-Path $projectRoot 'src'
$testFile = Join-Path $projectRoot 'tests\SwitcherTests.cs'

$sources = Get-ChildItem -Path $srcDir -Filter '*.cs' -Recurse | ForEach-Object { $_.FullName }
$allFiles = @($sources) + @($testFile)

$argsList = @(
    '/nologo',
    '/target:exe',
    '/platform:x64',
    '/utf8output',
    '/main:DesktopFolderSwitcher.Tests.SwitcherTests',
    "/out:$testExe",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Runtime.Serialization.dll'
) + $allFiles

Write-Output "[test] Compiling test runner -> $testExe"
$ErrorActionPreference = 'Continue'
$compileOut = & $cscPath @argsList 2>&1
$compileExit = $LASTEXITCODE
$ErrorActionPreference = 'Stop'

if ($compileOut) {
    $compileOut | ForEach-Object { Write-Output $_ }
}
if ($compileExit -ne 0) {
    throw "Test compilation failed with exit code $compileExit"
}

Write-Output "[test] Running test suite..."
$ErrorActionPreference = 'Continue'
& $testExe
$testExit = $LASTEXITCODE
$ErrorActionPreference = 'Stop'

if (Test-Path $testExe) {
    Remove-Item -Path $testExe -Force
}

if ($testExit -ne 0) {
    throw "Tests failed with exit code $testExit"
}

Write-Output "[test] All tests passed."
exit 0
