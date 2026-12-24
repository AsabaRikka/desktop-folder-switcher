# MEMORY.md — 架构决策与踩坑记录

## 技术栈与构建决策
- 本机无 .NET SDK，使用系统内置 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 零依赖编译原生 WinForms 64 位 `.exe`。
- 必须强制 `/platform:x64`：跨进程读写 `explorer.exe` 桌面 `SysListView32` 图标坐标时，`LVITEMW` 结构体中的指针字段宽度必须与 64 位 `explorer.exe` 一致。
- 零第三方库：JSON 序列化使用 .NET 4.x 内置 `System.Runtime.Serialization.Json.DataContractJsonSerializer` + `JsonReaderWriterFactory.CreateJsonWriter(..., indent: true)`。

## 关键业务边界
- 首次启动自动捕获当前系统桌面路径作为 `DefaultDesktopPath` 并落盘到 `configs/config.json`，后续无论如何切换都不覆盖该默认路径（除非用户显式在配置中修改）。
- 切换流程：先保存当前目录图标坐标 -> `SHSetKnownFolderPath` -> 刷新桌面视图 -> 等待新列表加载后按文件名恢复目标目录图标坐标。
- 单实例 IPC：主实例通过命名 Mutex `Local\DesktopFolderSwitcher_SingleInstance` 占位，并创建隐藏消息窗接收全局热键与 `WM_COPYDATA`。右键菜单唤起的新进程将命令转发给主实例后立即退出。
- 所有配置与日志留在项目目录 `configs/`、`logs/`，不污染 C 盘 AppData。
