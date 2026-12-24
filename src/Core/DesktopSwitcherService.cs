using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using DesktopFolderSwitcher.Models;
using DesktopFolderSwitcher.Storage;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.Core
{
    public interface IDesktopPlatform
    {
        string GetCurrentDesktopPath();
        void SetDesktopPath(string targetPath);
        List<IconPosition> CaptureIcons();
        int RestoreIcons(IList<IconPosition> savedIcons);
    }

    public sealed class Win32DesktopPlatform : IDesktopPlatform
    {
        public string GetCurrentDesktopPath()
        {
            return DesktopPathApi.GetCurrentDesktopPath();
        }

        public void SetDesktopPath(string targetPath)
        {
            DesktopPathApi.SetDesktopPath(targetPath);
        }

        public List<IconPosition> CaptureIcons()
        {
            return DesktopIconApi.CaptureIcons();
        }

        public int RestoreIcons(IList<IconPosition> savedIcons)
        {
            return DesktopIconApi.RestoreIcons(savedIcons);
        }
    }

    public sealed class SwitchResult
    {
        public bool Success { get; private set; }
        public string Message { get; private set; }
        public string ActivePath { get; private set; }
        public int RestoredIconCount { get; private set; }

        public SwitchResult(bool success, string message, string activePath, int restoredIconCount)
        {
            Success = success;
            Message = message;
            ActivePath = activePath;
            RestoredIconCount = restoredIconCount;
        }
    }

    public sealed class DesktopSwitcherService
    {
        private readonly ConfigStore _configStore;
        private readonly LayoutStore _layoutStore;
        private readonly IDesktopPlatform _platform;
        private readonly AppLogger _logger;
        private readonly int _restoreDelayMs;

        public AppConfig Config { get; private set; }
        public event Action DesktopStateChanged;

        public DesktopSwitcherService(
            ConfigStore configStore,
            LayoutStore layoutStore,
            IDesktopPlatform platform,
            AppLogger logger,
            int restoreDelayMs)
        {
            _configStore = configStore;
            _layoutStore = layoutStore;
            _platform = platform;
            _logger = logger;
            _restoreDelayMs = restoreDelayMs < 0 ? 0 : restoreDelayMs;

            string current = _platform.GetCurrentDesktopPath();
            Config = _configStore.Load(current);
        }

        public string GetCurrentDesktopPath()
        {
            return ConfigStore.NormalizePath(_platform.GetCurrentDesktopPath());
        }

        public bool IsUsingDefaultDesktop()
        {
            string current = GetCurrentDesktopPath();
            string defaultPath = ConfigStore.NormalizePath(Config.DefaultDesktopPath);
            return string.Equals(current, defaultPath, StringComparison.OrdinalIgnoreCase);
        }

        public SwitchResult SwitchTo(string targetFolderPath)
        {
            if (string.IsNullOrWhiteSpace(targetFolderPath))
            {
                return new SwitchResult(false, "目标文件夹路径为空。", GetCurrentDesktopPath(), 0);
            }

            string normalizedTarget;
            try
            {
                normalizedTarget = ConfigStore.NormalizePath(targetFolderPath);
            }
            catch (Exception ex)
            {
                return new SwitchResult(false, "无效的路径: " + ex.Message, GetCurrentDesktopPath(), 0);
            }

            if (!Directory.Exists(normalizedTarget))
            {
                return new SwitchResult(false, "目标文件夹不存在: " + normalizedTarget, GetCurrentDesktopPath(), 0);
            }

            string currentPath = GetCurrentDesktopPath();
            if (string.Equals(currentPath, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                return new SwitchResult(true, "当前桌面已经是该目录。", currentPath, 0);
            }

            try
            {
                if (Config.SaveIconLayouts && !string.IsNullOrEmpty(currentPath))
                {
                    var currentIcons = _platform.CaptureIcons();
                    if (currentIcons != null && currentIcons.Count > 0)
                    {
                        _layoutStore.SaveLayout(currentPath, currentIcons);
                        _logger.Info(string.Format("Saved {0} icon positions for {1}", currentIcons.Count, currentPath));
                    }
                }

                _platform.SetDesktopPath(normalizedTarget);
                _logger.Info(string.Format("Switched desktop: {0} -> {1}", currentPath, normalizedTarget));

                int restored = 0;
                if (Config.SaveIconLayouts)
                {
                    var targetLayout = _layoutStore.GetLayout(normalizedTarget);
                    if (targetLayout != null && targetLayout.Count > 0)
                    {
                        if (_restoreDelayMs > 0)
                        {
                            Thread.Sleep(_restoreDelayMs);
                        }
                        restored = _platform.RestoreIcons(targetLayout);
                        _logger.Info(string.Format("Restored {0} icon positions for {1}", restored, normalizedTarget));
                    }
                }

                RaiseStateChanged();
                return new SwitchResult(true, "已切换桌面到: " + normalizedTarget, normalizedTarget, restored);
            }
            catch (Exception ex)
            {
                _logger.Error("SwitchTo failed: " + normalizedTarget, ex);
                return new SwitchResult(false, "切换失败: " + ex.Message, GetCurrentDesktopPath(), 0);
            }
        }

        public SwitchResult RestoreDefaultDesktop()
        {
            if (string.IsNullOrWhiteSpace(Config.DefaultDesktopPath))
            {
                return new SwitchResult(false, "未配置默认桌面路径。", GetCurrentDesktopPath(), 0);
            }
            return SwitchTo(Config.DefaultDesktopPath);
        }

        public void SaveConfig()
        {
            _configStore.Save(Config);
            RaiseStateChanged();
        }

        public void AddOrUpdateFavorite(string name, string folderPath)
        {
            string normalized = ConfigStore.NormalizePath(folderPath);
            string displayName = string.IsNullOrWhiteSpace(name)
                ? Path.GetFileName(normalized)
                : name.Trim();
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = normalized;
            }

            for (int i = 0; i < Config.Favorites.Count; i++)
            {
                if (string.Equals(ConfigStore.NormalizePath(Config.Favorites[i].Path), normalized, StringComparison.OrdinalIgnoreCase))
                {
                    Config.Favorites[i].Name = displayName;
                    Config.Favorites[i].Path = normalized;
                    SaveConfig();
                    return;
                }
            }

            Config.Favorites.Add(new FavoriteFolder(displayName, normalized));
            SaveConfig();
        }

        private void RaiseStateChanged()
        {
            var handler = DesktopStateChanged;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
