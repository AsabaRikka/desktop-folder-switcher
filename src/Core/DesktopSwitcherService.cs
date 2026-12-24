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
        string GetCurrentVirtualDesktopId();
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

        public string GetCurrentVirtualDesktopId()
        {
            return VirtualDesktopWatcher.GetCurrentVirtualDesktopId();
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
            return SwitchToInternal(targetFolderPath, true);
        }

        private SwitchResult SwitchToInternal(string targetFolderPath, bool bindToCurrentVirtualDesktop)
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

            if (bindToCurrentVirtualDesktop && Config.EnableVirtualDesktopSync)
            {
                BindCurrentVirtualDesktop(normalizedTarget);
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
                        restored = RestoreLayoutReliably(targetLayout);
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

        public SwitchResult RestoreSavedLayoutForCurrentDesktop()
        {
            string currentPath = GetCurrentDesktopPath();
            var saved = _layoutStore.GetLayout(currentPath);
            if (saved == null || saved.Count == 0)
            {
                return new SwitchResult(false, "当前目录暂无已保存的图标布局。", currentPath, 0);
            }
            int restored = RestoreLayoutReliably(saved);
            _logger.Info(string.Format("Manually restored {0} icon positions for {1}", restored, currentPath));
            return new SwitchResult(true, string.Format("已恢复 {0} 个图标位置。", restored), currentPath, restored);
        }

        private int RestoreLayoutReliably(List<IconPosition> targetLayout)
        {
            if (_restoreDelayMs <= 0)
            {
                return _platform.RestoreIcons(targetLayout);
            }

            var expectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < targetLayout.Count; i++)
            {
                if (!string.IsNullOrEmpty(targetLayout[i].Name))
                {
                    expectedNames.Add(targetLayout[i].Name);
                }
            }

            int waited = 0;
            int step = 150;
            int maxWait = Math.Max(_restoreDelayMs, 1800);
            while (waited < maxWait)
            {
                Thread.Sleep(step);
                waited += step;
                var live = _platform.CaptureIcons();
                if (CountMatchedNames(live, expectedNames) >= Math.Min(expectedNames.Count, Math.Max(1, expectedNames.Count - 1)))
                {
                    break;
                }
            }

            int restored = _platform.RestoreIcons(targetLayout);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                Thread.Sleep(350);
                var after = _platform.CaptureIcons();
                if (!HasPositionDrift(after, targetLayout, 4))
                {
                    break;
                }
                restored = _platform.RestoreIcons(targetLayout);
            }

            return restored;
        }

        private static int CountMatchedNames(List<IconPosition> icons, HashSet<string> expectedNames)
        {
            if (icons == null || icons.Count == 0)
            {
                return 0;
            }
            int matched = 0;
            for (int i = 0; i < icons.Count; i++)
            {
                if (expectedNames.Contains(icons[i].Name))
                {
                    matched++;
                }
            }
            return matched;
        }

        private static bool HasPositionDrift(List<IconPosition> actual, List<IconPosition> expected, int tolerancePx)
        {
            if (actual == null || actual.Count == 0)
            {
                return false;
            }
            var map = new Dictionary<string, IconPosition>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < expected.Count; i++)
            {
                if (!string.IsNullOrEmpty(expected[i].Name) && !map.ContainsKey(expected[i].Name))
                {
                    map[expected[i].Name] = expected[i];
                }
            }
            for (int i = 0; i < actual.Count; i++)
            {
                IconPosition target;
                if (map.TryGetValue(actual[i].Name, out target))
                {
                    if (Math.Abs(actual[i].X - target.X) > tolerancePx ||
                        Math.Abs(actual[i].Y - target.Y) > tolerancePx)
                    {
                        return true;
                    }
                }
            }
            return false;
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

        public string GetBoundFolderForVirtualDesktop(string desktopId)
        {
            if (!string.IsNullOrWhiteSpace(desktopId) && Config.VirtualDesktopBindings != null)
            {
                for (int i = 0; i < Config.VirtualDesktopBindings.Count; i++)
                {
                    var binding = Config.VirtualDesktopBindings[i];
                    if (binding != null &&
                        string.Equals(binding.DesktopId, desktopId, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(binding.FolderPath))
                    {
                        return ConfigStore.NormalizePath(binding.FolderPath);
                    }
                }
            }
            return string.Empty;
        }

        public void SetVirtualDesktopBinding(string desktopId, string folderPath)
        {
            if (string.IsNullOrWhiteSpace(desktopId))
            {
                return;
            }
            string normalized = string.IsNullOrWhiteSpace(folderPath)
                ? string.Empty
                : ConfigStore.NormalizePath(folderPath);

            for (int i = Config.VirtualDesktopBindings.Count - 1; i >= 0; i--)
            {
                if (string.Equals(Config.VirtualDesktopBindings[i].DesktopId, desktopId, StringComparison.OrdinalIgnoreCase))
                {
                    Config.VirtualDesktopBindings.RemoveAt(i);
                }
            }

            if (!string.IsNullOrEmpty(normalized))
            {
                Config.VirtualDesktopBindings.Add(new VirtualDesktopBinding(desktopId, normalized));
            }
            SaveConfig();
        }

        private void BindCurrentVirtualDesktop(string normalizedTarget)
        {
            string currentVd = _platform.GetCurrentVirtualDesktopId();
            if (string.IsNullOrWhiteSpace(currentVd))
            {
                return;
            }
            string defaultPath = ConfigStore.NormalizePath(Config.DefaultDesktopPath);
            string toStore = string.Equals(normalizedTarget, defaultPath, StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : normalizedTarget;
            SetVirtualDesktopBinding(currentVd, toStore);
        }

        public SwitchResult HandleVirtualDesktopChanged(string newDesktopId)
        {
            if (!Config.EnableVirtualDesktopSync || string.IsNullOrWhiteSpace(newDesktopId))
            {
                return null;
            }
            string bound = GetBoundFolderForVirtualDesktop(newDesktopId);
            string target = string.IsNullOrEmpty(bound) ? Config.DefaultDesktopPath : bound;
            if (string.IsNullOrWhiteSpace(target))
            {
                return null;
            }
            _logger.Info(string.Format("Virtual desktop switched to {0} -> target {1}", newDesktopId, target));
            return SwitchToInternal(target, false);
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
