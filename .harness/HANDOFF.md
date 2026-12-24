# HANDOFF.md

## 目标与验收条件
- 目标：支持 Windows 原生虚拟桌面与不同文件夹的绑定联动（随 `Win+Ctrl+←/→` 自动切换桌面目录与图标布局），并重新打包 `v1.1.0` 绿色便携版。
- 验收条件：
  - `scripts/build.ps1` 编译 25 个 C# 文件零报错。
  - `scripts/test.ps1` 8/8 测试全部通过（含虚拟桌面绑定编排测试与本机注册表只读读取）。
  - 所有手写源码均低于 400 行（当前最大 391 行）。
  - 产出干净的 `dist/DesktopFolderSwitcher-v1.1.0-win-x64.zip`。

## 分支与验证基线
- 分支：`master`
- 验证命令与结果：
  - `scripts/build.ps1`：退出码 0（25 个 C# 文件）。
  - `scripts/test.ps1`：退出码 0，8/8 通过（实测读取到 2 个虚拟桌面）。
  - `scripts/package.ps1 -Version 1.1.0`：产出干净便携 zip 包。

## Done
- 扩展 `src/Models/AppConfig.cs`：`EnableVirtualDesktopSync` 与 `VirtualDesktopBindings`。
- 新增 `src/Win32/VirtualDesktopWatcher.cs`：通过 `RegNotifyChangeKeyValue` 监听 `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops`，零轮询、无未公开 COM 依赖。
- 扩展 `src/Core/DesktopSwitcherService.cs`：虚拟桌面绑定存取与自动切换联动。
- 新增 `src/UI/Controls/VirtualDesktopPanel.cs`，升级 `QuickSwitchForm` 胶囊分页为「目录 / 虚拟桌面 / 设置」，在 `SettingsPanel` 新增「虚拟桌面联动」开关，接入 `TrayApplicationContext`。
- 补充 `tests/SwitcherTests.cs` 2 个虚拟桌面相关测试用例。

## Pending
- 无。

## Blockers
- 无。

## 受保护的用户改动
- `configs/config.json`、`configs/layouts.json`（运行期本地数据，已被 `.gitignore` 忽略）。

## 下一会话第一条安全验证命令
```powershell
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
```
预期结果：8/8 测试全部 `[PASS]`，退出码 0。
