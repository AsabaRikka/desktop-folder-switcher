param(
    [switch]$PauseOnExit
)

$ErrorActionPreference = 'Stop'
$exitCode = 0

try {
    $projectRoot = Split-Path -Parent $PSScriptRoot
    $cscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path $cscPath)) {
        throw "csc.exe not found at $cscPath"
    }

    $buildDir = Join-Path $projectRoot 'build'
    if (-not (Test-Path $buildDir)) {
        New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
    }

    $outExe = Join-Path $buildDir 'DesktopFolderSwitcher.exe'
    $srcDir = Join-Path $projectRoot 'src'
    $sources = Get-ChildItem -Path $srcDir -Filter '*.cs' -Recurse | ForEach-Object { $_.FullName }
    if (-not $sources -or $sources.Count -eq 0) {
        throw "No C# source files found under $srcDir"
    }

    $argsList = @(
        '/nologo',
        '/target:winexe',
        '/platform:x64',
        '/optimize+',
        '/utf8output',
        "/out:$outExe",
        '/reference:System.dll',
        '/reference:System.Core.dll',
        '/reference:System.Drawing.dll',
        '/reference:System.Windows.Forms.dll',
        '/reference:System.Runtime.Serialization.dll'
    ) + $sources

    Write-Output "[build] Compiling $($sources.Count) C# files -> $outExe"
    $ErrorActionPreference = 'Continue'
    $output = & $cscPath @argsList 2>&1
    $cscExit = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'

    if ($output) {
        $output | ForEach-Object { Write-Output $_ }
    }
    if ($cscExit -ne 0) {
        throw "Compilation failed with exit code $cscExit"
    }

    Write-Output "[build] OK: $outExe"
}
catch {
    Write-Error $_
    $exitCode = 1
}
finally {
    if ($PauseOnExit) {
        Read-Host 'Press Enter to close'
    }
}

exit $exitCode
