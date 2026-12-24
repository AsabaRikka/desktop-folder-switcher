# HANDOFF.md

## 目标与验收条件
- 目标：构建零第三方依赖的 Windows 原生 64 位桌面文件夹切换器（`DesktopFolderSwitcher.exe`），支持系统托盘、全局快捷键弹窗、HKCU 右键菜单“设为临时桌面”、退出自动还原默认桌面、常用目录管理及各目录图标位置记忆/恢复。
- 验收条件：
  - PowerShell 脚本均通过 PS 5.1 语法解析校验。
  - `csc.exe` `/platform:x64` 零报错编译出 `build/DesktopFolderSwitcher.exe`。
  - 自动化测试全部通过，且实测可只读获取真实桌面路径与桌面图标坐标。
  - 源码按职责模块化拆分，无超 400 行文件，无越界写入 C 盘。

## 分支与验证基线
- 分支：`master`（首次初始化提交）
- 验证命令与结果：
  - PS 5.1 `Parser::ParseFile` 校验 `scripts/build.ps1`、`scripts/run.ps1`、`scripts/test.ps1`：全部 `errors=0`。
  - `powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1`：退出码 0，产出 `build\DesktopFolderSwitcher.exe`（45,568 字节）。
  - `powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1`：退出码 0，6/6 用例通过（实测捕获真实桌面 `D:\tanyu\Desktop` 及 9 个桌面图标坐标）。

## Done
- 工程初始化（`.gitignore`、`AGENTS.md`、`README.md`、`.harness/MEMORY.md`、`configs/config.example.json`）。
- 数据模型与本地 JSON 存储（`src/Models/*`、`src/Storage/*`）。
- Win32 底层封装（`DesktopPathApi`、`DesktopIconApi`、`ContextMenuRegistry`、`HotkeyWindow`）。
- 核心切换编排与日志（`DesktopSwitcherService`、`AppLogger`）。
- 原生托盘图标、快捷切换弹窗与管理设置窗（`TrayApplicationContext`、`QuickSwitchForm`、`ManageFavoritesForm`、`TrayIconFactory`、`Program`）。
- 构建/启动/测试脚本与自动化单元测试（`build.bat`、`run.bat`、`scripts/*`、`tests/SwitcherTests.cs`）。

## Pending
- 未在自动化测试中修改用户真实桌面路径和 HKCU 右键菜单（留待用户实际启动 `run.bat` 后按需交互验证）。

## Blockers
- 无。

## 受保护的用户改动
- 无（新建独立项目）。

## 下一会话第一条安全验证命令
```powershell
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
```
预期结果：编译并运行 6 个测试全部 `[PASS]`，退出码 0，不改动真实桌面路径。
