# AGENTS.md — 桌面文件夹切换器

## 构建、启动与校验命令
- 编译：`powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1`
- 启动：`powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\run.ps1`
- 测试：`powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1`
- 编译器：系统自带 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（`/platform:x64`，零第三方依赖）

## 目录职责
- `src/Models/`：配置与图标布局数据模型
- `src/Storage/`：JSON 持久化（配置、图标布局）
- `src/Win32/`：桌面路径热切换、图标坐标跨进程读写、HKCU 右键菜单、全局热键与 IPC
- `src/Core/`：桌面切换编排服务与本地日志
- `src/UI/`：系统托盘、快捷切换弹窗、常用目录管理窗
- `scripts/`：PowerShell 5.1 构建/启动/测试脚本；根目录 `.bat` 仅作纯 ASCII 薄壳
- `configs/`：运行期配置与布局存储（`config.json`/`layouts.json` 不入库）
- `tests/`：自动化单元测试（禁止改写真实桌面路径）

## 项目禁区
- 必须以 `x64` 编译以匹配 64 位 `explorer.exe` 结构体布局。
- 所有配置、布局与日志均写入项目本地 `configs/` 与 `logs/`，不写入 C 盘 AppData。
- 自动化测试只允许只读检测真实桌面，严禁在测试中篡改用户真实桌面目录或右键菜单。
