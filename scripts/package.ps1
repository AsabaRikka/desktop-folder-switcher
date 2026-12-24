param(
    [string]$Version = '1.0.0',
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $projectRoot 'build\DesktopFolderSwitcher.exe'

if ($Rebuild -or -not (Test-Path $exePath)) {
    $buildScript = Join-Path $PSScriptRoot 'build.ps1'
    & $buildScript
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

if (-not (Test-Path $exePath)) {
    throw "Executable not found: $exePath"
}

$distRoot = Join-Path $projectRoot 'dist'
$pkgName = "DesktopFolderSwitcher-v$Version-win-x64"
$stageDir = Join-Path $distRoot $pkgName
$zipPath = Join-Path $distRoot "$pkgName.zip"

if (Test-Path $stageDir) {
    Remove-Item -Path $stageDir -Recurse -Force
}
if (Test-Path $zipPath) {
    Remove-Item -Path $zipPath -Force
}

New-Item -ItemType Directory -Path $stageDir -Force | Out-Null
Copy-Item -Path $exePath -Destination (Join-Path $stageDir 'DesktopFolderSwitcher.exe') -Force

$readmeLines = @(
    '桌面文件夹切换器 (DesktopFolderSwitcher) 绿色便携版',
    '====================================================',
    '',
    '1. 运行环境',
    '   - Windows 10 / 11 (64位)，无需安装额外运行库。',
    '',
    '2. 快速上手',
    '   - 双击 DesktopFolderSwitcher.exe 启动，程序会常驻右下角系统托盘。',
    '   - 左键点击托盘图标，或按全局快捷键 Ctrl+Alt+D，呼出切换面板。',
    '   - 首次运行会自动记住你电脑原有的默认桌面路径，永不丢失。',
    '   - 托盘图标颜色区分状态：蓝色 = 默认桌面，橙色 = 临时桌面。',
    '',
    '3. 主要功能',
    '   - 临时选文件夹：把任意本地文件夹秒变当前桌面，直接在桌面上操作文件。',
    '   - 虚拟桌面联动：在「虚拟桌面」页给桌面 1 / 桌面 2 绑定不同文件夹，按 Win+Ctrl+←/→ 自动切换。',
    '   - 常用目录收藏：点击列表底部「添加常用目录」固定高频文件夹，右键可移除。',
    '   - 文件夹右键菜单：切换到「设置」页开启后，右键任意文件夹即可选「设为临时桌面」。',
    '   - 记忆图标位置：切换目录前后自动保存并恢复各目录的桌面图标排版。',
    '   - 退出自动还原：默认开启，退出程序或注销/关机前自动切回原默认桌面。',
    '',
    '4. 卸载方式',
    '   - 如开启过文件夹右键菜单，先在「设置」页关闭该开关。',
    '   - 退出程序后直接删除本文件夹即可（所有配置与日志均保存在本目录下，不写入 C 盘 AppData）。'
)
$readmePath = Join-Path $stageDir '使用说明.txt'
[System.IO.File]::WriteAllLines($readmePath, $readmeLines, (New-Object System.Text.UTF8Encoding($true)))

Compress-Archive -Path $stageDir -DestinationPath $zipPath -CompressionLevel Optimal

$hash = (Get-FileHash -Path $zipPath -Algorithm SHA256).Hash
$sizeKb = [Math]::Round((Get-Item $zipPath).Length / 1KB, 2)

Write-Output "[package] OK: $zipPath ($sizeKb KB)"
Write-Output "[package] SHA256: $hash"
exit 0
