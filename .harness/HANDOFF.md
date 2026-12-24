# HANDOFF.md

## 目标与验收条件
- 目标：将桌面文件夹切换器 UI 全面重构为现代托盘弹出卡片风格（参照 CC Switch 风格：无原生标题栏、Win11 DWM 原生圆角阴影、Per-Monitor V2 高 DPI 清晰渲染、胶囊分段切换器、圆形矢量图标卡片行、iOS/Fluent 拨动开关与内置设置页）。
- 验收条件：
  - `csc.exe` `/platform:x64` 零报错编译出 `build/DesktopFolderSwitcher.exe`。
  - 自动化测试全部通过。
  - 所有手写源码文件按职责拆分且均低于 400 行（当前最大 369 行）。

## 分支与验证基线
- 分支：`master`（基于 `e068105` 提交 UI 重构）
- 验证命令与结果：
  - `powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1`：退出码 0（23 个 C# 文件）。
  - `powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1`：退出码 0，6/6 通过。
  - 已启动新版 `build\DesktopFolderSwitcher.exe --show` 供用户现场查看右下角托盘弹出卡片。

## Done
- 新增 `src/Win32/WindowStyleApi.cs`：启用 Per-Monitor V2 高 DPI 感知与 Win11 DWM 圆角/边框色。
- 新增 `src/UI/ThemePalette.cs`：统一浅色大厂色板、圆角绘制与高精抗锯齿矢量图标。
- 新增 `src/UI/Controls/` 自绘组件库：`SegmentedTabs`、`ToggleSwitch`、`FolderCardList`、`PopoverHeaderBar`、`PopoverFooterBar`。
- 新增 `src/UI/SettingsPanel.cs`：内嵌卡片式设置页（图标布局开关、HKCU 右键菜单开关、全局快捷键、默认桌面路径展示），移除旧版 `ManageFavoritesForm.cs`。
- 重构 `src/UI/QuickSwitchForm.cs` 与 `src/UI/TrayApplicationContext.cs`：贴靠右下角托盘、失焦自动收起、支持键盘上下与回车秒切。

## Pending
- 用户实机交互体验后按需微调配色、字号或动画细节。

## Blockers
- 无。

## 受保护的用户改动
- `configs/config.json`（运行期自动生成的用户本地配置，已在 `.gitignore` 忽略）。

## 下一会话第一条安全验证命令
```powershell
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
```
预期结果：编译并运行 6 个测试全部 `[PASS]`，退出码 0。
