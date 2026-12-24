using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Models;
using DesktopFolderSwitcher.Storage;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.Tests
{
    public static class SwitcherTests
    {
        private sealed class FakeDesktopPlatform : IDesktopPlatform
        {
            public string CurrentPath { get; set; }
            public string CurrentVirtualDesktopId { get; set; }
            public Dictionary<string, List<IconPosition>> LiveIconsByFolder = new Dictionary<string, List<IconPosition>>(StringComparer.OrdinalIgnoreCase);
            public List<IconPosition> LastRestoredIcons;

            public string GetCurrentDesktopPath()
            {
                return CurrentPath;
            }

            public void SetDesktopPath(string targetPath)
            {
                CurrentPath = targetPath;
            }

            public List<IconPosition> CaptureIcons()
            {
                List<IconPosition> icons;
                if (LiveIconsByFolder.TryGetValue(CurrentPath, out icons))
                {
                    return new List<IconPosition>(icons);
                }
                return new List<IconPosition>();
            }

            public int RestoreIcons(IList<IconPosition> savedIcons)
            {
                LastRestoredIcons = new List<IconPosition>(savedIcons);
                return savedIcons.Count;
            }

            public string GetCurrentVirtualDesktopId()
            {
                return CurrentVirtualDesktopId ?? string.Empty;
            }
        }

        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            Run("ConfigStore_LoadsAndPersistsDefaultDesktop", TestConfigStore);
            Run("LayoutStore_SavesAndRetrievesNormalizedPath", TestLayoutStore);
            Run("HotkeyParser_ValidAndInvalidInputs", TestHotkeyParser);
            Run("CommandLineParser_ParsesSwitchAndFlags", TestCommandLineParser);
            Run("Service_SwitchSavesAndRestoresLayoutsAndRestoresDefault", TestSwitcherService);
            Run("Service_VirtualDesktopBindingAndAutoSync", TestVirtualDesktopBinding);
            Run("Win32ReadOnly_ReadsRealDesktopPathAndIconListView", TestWin32ReadOnly);
            Run("Win32ReadOnly_ReadsVirtualDesktopsFromRegistry", TestVirtualDesktopsReadOnly);

            Console.WriteLine(string.Format("Summary: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static string CreateTempDir()
        {
            string dir = Path.Combine(
                Path.GetFullPath("."),
                ".tmp",
                "test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void TestConfigStore()
        {
            string root = CreateTempDir();
            try
            {
                string cfgPath = Path.Combine(root, "config.json");
                var store = new ConfigStore(cfgPath);
                var cfg = store.Load(@"D:\DefaultDesktop\");
                Assert(File.Exists(cfgPath), "Config file should be created on first load.");
                Assert(string.Equals(cfg.DefaultDesktopPath, @"D:\DefaultDesktop", StringComparison.OrdinalIgnoreCase), "Default path should be normalized.");
                Assert(cfg.RestoreOnExit, "RestoreOnExit should default to true.");
                Assert(cfg.SaveIconLayouts, "SaveIconLayouts should default to true.");

                cfg.Favorites.Add(new FavoriteFolder("Work", @"D:\Work"));
                store.Save(cfg);

                var reloaded = store.Load(@"D:\OtherDesktop");
                Assert(string.Equals(reloaded.DefaultDesktopPath, @"D:\DefaultDesktop", StringComparison.OrdinalIgnoreCase), "Existing default desktop must not be overwritten.");
                Assert(reloaded.Favorites.Count == 1 && reloaded.Favorites[0].Name == "Work", "Favorites should persist.");
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static void TestLayoutStore()
        {
            string root = CreateTempDir();
            try
            {
                string layoutPath = Path.Combine(root, "layouts.json");
                var store = new LayoutStore(layoutPath);
                var icons = new List<IconPosition>
                {
                    new IconPosition("readme.txt", 120, 240),
                    new IconPosition("project", 300, 120)
                };
                store.SaveLayout(@"D:\FolderA\", icons);

                var loaded = store.GetLayout(@"d:\foldera");
                Assert(loaded != null && loaded.Count == 2, "Layout should match case-insensitively and ignore trailing slash.");
                Assert(loaded[0].Name == "readme.txt" && loaded[0].X == 120 && loaded[0].Y == 240, "First icon coords mismatch.");
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static void TestHotkeyParser()
        {
            uint mod;
            Keys key;
            Assert(HotkeyWindow.TryParseHotkey("Ctrl+Alt+D", out mod, out key), "Ctrl+Alt+D should parse.");
            Assert(key == Keys.D && mod != 0, "Parsed key/modifiers incorrect.");
            Assert(!HotkeyWindow.TryParseHotkey("D", out mod, out key), "Hotkey without modifier should be rejected.");
            Assert(!HotkeyWindow.TryParseHotkey("Ctrl+InvalidKeyName", out mod, out key), "Invalid key should be rejected.");
        }

        private static void TestCommandLineParser()
        {
            var o1 = Program.ParseArgs(new[] { "--switch", @"D:\Tmp" });
            Assert(o1.SwitchPath == @"D:\Tmp" && !o1.Restore, "Switch arg failed.");

            var o2 = Program.ParseArgs(new[] { "--restore" });
            Assert(o2.Restore && string.IsNullOrEmpty(o2.SwitchPath), "Restore arg failed.");

            var o3 = Program.ParseArgs(new[] { "--install-menu" });
            Assert(o3.InstallMenu && !o3.UninstallMenu, "InstallMenu arg failed.");
        }

        private static void TestSwitcherService()
        {
            string root = CreateTempDir();
            try
            {
                string defaultDir = Path.Combine(root, "DefaultDesk");
                string tempDir = Path.Combine(root, "TempProject");
                Directory.CreateDirectory(defaultDir);
                Directory.CreateDirectory(tempDir);

                var platform = new FakeDesktopPlatform();
                platform.CurrentPath = defaultDir;
                platform.LiveIconsByFolder[defaultDir] = new List<IconPosition>
                {
                    new IconPosition("Recycle Bin", 20, 20),
                    new IconPosition("notes.md", 20, 120)
                };
                platform.LiveIconsByFolder[tempDir] = new List<IconPosition>
                {
                    new IconPosition("spec.docx", 400, 80)
                };

                var configStore = new ConfigStore(Path.Combine(root, "config.json"));
                var layoutStore = new LayoutStore(Path.Combine(root, "layouts.json"));
                var logger = new AppLogger(Path.Combine(root, "app.log"));
                var service = new DesktopSwitcherService(configStore, layoutStore, platform, logger, 0);

                Assert(service.IsUsingDefaultDesktop(), "Should start on default desktop.");

                var r1 = service.SwitchTo(tempDir);
                Assert(r1.Success, "Switch to tempDir should succeed: " + r1.Message);
                Assert(!service.IsUsingDefaultDesktop(), "Should now be on temporary desktop.");

                var savedDefaultLayout = layoutStore.GetLayout(defaultDir);
                Assert(savedDefaultLayout != null && savedDefaultLayout.Count == 2, "Default desktop layout should have been saved.");

                var r2 = service.RestoreDefaultDesktop();
                Assert(r2.Success, "Restore default should succeed: " + r2.Message);
                Assert(service.IsUsingDefaultDesktop(), "Should be back on default desktop.");
                Assert(r2.RestoredIconCount == 2, "Should restore 2 icons for default desktop.");
                Assert(platform.LastRestoredIcons != null && platform.LastRestoredIcons.Count == 2, "Platform RestoreIcons should be invoked.");

                var rMissing = service.SwitchTo(Path.Combine(root, "DoesNotExist"));
                Assert(!rMissing.Success, "Non-existent folder must fail.");
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static void TestVirtualDesktopBinding()
        {
            string root = CreateTempDir();
            try
            {
                string defaultDir = Path.Combine(root, "DefaultDesk");
                string vd2Dir = Path.Combine(root, "WorkDesk");
                Directory.CreateDirectory(defaultDir);
                Directory.CreateDirectory(vd2Dir);

                var platform = new FakeDesktopPlatform();
                platform.CurrentPath = defaultDir;

                var configStore = new ConfigStore(Path.Combine(root, "config.json"));
                var layoutStore = new LayoutStore(Path.Combine(root, "layouts.json"));
                var logger = new AppLogger(Path.Combine(root, "app.log"));
                var service = new DesktopSwitcherService(configStore, layoutStore, platform, logger, 0);

                string vd1 = "{11111111-1111-1111-1111-111111111111}";
                string vd2 = "{22222222-2222-2222-2222-222222222222}";
                platform.CurrentVirtualDesktopId = vd2;
                var rManual = service.SwitchTo(vd2Dir);
                Assert(rManual.Success, "Manual switch on vd2 should succeed.");
                Assert(string.Equals(service.GetBoundFolderForVirtualDesktop(vd2), vd2Dir, StringComparison.OrdinalIgnoreCase), "SwitchTo should auto-bind current virtual desktop.");

                platform.CurrentVirtualDesktopId = vd1;
                var rBack = service.HandleVirtualDesktopChanged(vd1);
                Assert(rBack != null && rBack.Success, "Unbound vd1 should fall back to default desktop.");
                Assert(string.Equals(platform.CurrentPath, defaultDir, StringComparison.OrdinalIgnoreCase), "Active path should be defaultDir.");

                platform.CurrentVirtualDesktopId = vd2;
                var rSwitch = service.HandleVirtualDesktopChanged(vd2);
                Assert(rSwitch != null && rSwitch.Success, "Switching back to vd2 should auto-restore vd2Dir.");
                Assert(string.Equals(platform.CurrentPath, vd2Dir, StringComparison.OrdinalIgnoreCase), "Active path should be vd2Dir.");

                service.Config.EnableVirtualDesktopSync = false;
                var rDisabled = service.HandleVirtualDesktopChanged(vd1);
                Assert(rDisabled == null, "Disabled sync should not trigger switch.");
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static void TestVirtualDesktopsReadOnly()
        {
            string currentId = VirtualDesktopWatcher.GetCurrentVirtualDesktopId();
            var list = VirtualDesktopWatcher.GetVirtualDesktops();
            Assert(list != null, "Virtual desktops list should not be null.");
            Console.WriteLine(string.Format("  -> Virtual desktops count: {0}, current: {1}", list.Count, currentId));
        }

        private static void TestWin32ReadOnly()
        {
            string realDesktop = DesktopPathApi.GetCurrentDesktopPath();
            Assert(!string.IsNullOrWhiteSpace(realDesktop) && Directory.Exists(realDesktop), "Real desktop path should exist: " + realDesktop);
            Console.WriteLine("  -> Real desktop path: " + realDesktop);

            var icons = DesktopIconApi.CaptureIcons();
            Assert(icons != null, "CaptureIcons must return non-null list.");
            Console.WriteLine("  -> Captured desktop icons count: " + icons.Count);
        }
    }
}
