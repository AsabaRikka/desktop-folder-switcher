# 桌面文件夹切换器 (DesktopFolderSwitcher)

轻量级 Windows 原生桌面文件夹切换工具。无需第三方依赖，直接通过系统自带的 .NET Framework 4.x `csc.exe` 编译为单个 64 位原生 `.exe`，支持将任意本地文件夹临时设为当前桌面并随时切回。

## 核心功能

- **热切换系统桌面目录**：调用 Win32 `SHSetKnownFolderPath(FOLDERID_Desktop)` 与 `SHChangeNotify`，无需重启 `explorer.exe` 即可切换桌面指向。
- **系统托盘常驻 + 状态区分**：蓝色图标代表默认桌面，琥珀色图标代表临时桌面；托盘右键可直接切换常用目录、临时选择任意目录或一键还原。
- **全局快捷键弹窗**：默认 `Ctrl+Alt+D` 呼出快速切换面板，支持键盘搜索、上下选择、回车即切。
- **退出自动还原默认桌面**：首次启动自动锁定并保存原始桌面路径（如 `D:\tanyu\Desktop`），退出程序时默认自动还原（可在托盘菜单切换开关）。
- **图标布局记忆与恢复**：切换前自动读取桌面 `SysListView32` 图标坐标并按目录存入 `configs/layouts.json`，切回该目录时自动恢复布局。
- **文件夹右键菜单集成**：可在「管理常用目录与设置」中一键注册/卸载 HKCU 右键菜单“设为临时桌面”（支持文件夹本身及文件夹空白处右键），通过单实例 IPC 通知正在运行的托盘主程序执行。

## 目录概览

- `src/Models/`：数据模型（`AppConfig`、`IconLayout`）
- `src/Storage/`：零依赖 JSON 序列化、配置与布局持久化
- `src/Win32/`：Win32 P/Invoke 封装（桌面路径切换、跨进程图标坐标读写、HKCU 右键菜单、全局热键与 `WM_COPYDATA` IPC）
- `src/Core/`：切换编排服务与日志
- `src/UI/`：系统托盘、快捷切换窗、常用目录管理窗
- `scripts/`：构建、启动与测试脚本（PowerShell 5.1 兼容）
- `configs/`：运行期生成的 `config.json` 与 `layouts.json`
- `build/`：编译产物 `DesktopFolderSwitcher.exe`

## 运行条件

- Windows 10 / 11（64 位）
- 系统内置 .NET Framework 4.x（自带 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）

## 快速启动与验证

1. **编译**：双击 `build.bat`，或运行：
   ```powershell
   powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
   ```
2. **启动**：双击 `run.bat`，或运行：
   ```powershell
   powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1
   ```
3. **运行测试**：
   ```powershell
   powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
   ```

## 注意事项

- 公共桌面 `C:\Users\Public\Desktop` 下的快捷方式属于全用户共享，切换用户桌面目录时仍会显示在桌面上。
- 处于临时桌面期间，浏览器默认下载到桌面或截图默认保存至桌面时，文件会写入当前激活的临时目录。
- 所有配置与日志均保存在项目目录的 `configs/` 和 `logs/` 下，不写入 C 盘用户目录或 AppData。
