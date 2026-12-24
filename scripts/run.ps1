$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $projectRoot 'build\DesktopFolderSwitcher.exe'

if (-not (Test-Path $exePath)) {
    $buildScript = Join-Path $PSScriptRoot 'build.ps1'
    & $buildScript
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

Start-Process -FilePath $exePath -WorkingDirectory $projectRoot
exit 0
