using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Storage;
using DesktopFolderSwitcher.UI;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher
{
    public sealed class CommandLineOptions
    {
        public string SwitchPath { get; set; }
        public bool Restore { get; set; }
        public bool InstallMenu { get; set; }
        public bool UninstallMenu { get; set; }
        public bool ShowQuickSwitch { get; set; }
    }

    public static class Program
    {
        private const string SingleInstanceMutexName = @"Local\DesktopFolderSwitcher_SingleInstance_v1";

        [STAThread]
        public static int Main(string[] args)
        {
            var options = ParseArgs(args);

            if (options.InstallMenu)
            {
                ContextMenuRegistry.Install(Application.ExecutablePath);
                return 0;
            }
            if (options.UninstallMenu)
            {
                ContextMenuRegistry.Uninstall();
                return 0;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    ForwardToRunningInstance(options);
                    return 0;
                }

                WindowStyleApi.EnableHighDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string projectRoot = ResolveProjectRoot();
                string configPath = Path.Combine(projectRoot, "configs", "config.json");
                string layoutPath = Path.Combine(projectRoot, "configs", "layouts.json");
                string logPath = Path.Combine(projectRoot, "logs", "app.log");

                var logger = new AppLogger(logPath);
                var configStore = new ConfigStore(configPath);
                var layoutStore = new LayoutStore(layoutPath);
                var platform = new Win32DesktopPlatform();
                var service = new DesktopSwitcherService(configStore, layoutStore, platform, logger, 450);

                using (var context = new TrayApplicationContext(service, logger, options))
                {
                    Application.Run(context);
                }
                return 0;
            }
        }

        public static CommandLineOptions ParseArgs(string[] args)
        {
            var opts = new CommandLineOptions();
            if (args == null)
            {
                return opts;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--switch", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    opts.SwitchPath = args[++i];
                }
                else if (string.Equals(arg, "--restore", StringComparison.OrdinalIgnoreCase))
                {
                    opts.Restore = true;
                }
                else if (string.Equals(arg, "--install-menu", StringComparison.OrdinalIgnoreCase))
                {
                    opts.InstallMenu = true;
                }
                else if (string.Equals(arg, "--uninstall-menu", StringComparison.OrdinalIgnoreCase))
                {
                    opts.UninstallMenu = true;
                }
                else if (string.Equals(arg, "--show", StringComparison.OrdinalIgnoreCase))
                {
                    opts.ShowQuickSwitch = true;
                }
            }
            return opts;
        }

        private static void ForwardToRunningInstance(CommandLineOptions options)
        {
            if (!string.IsNullOrWhiteSpace(options.SwitchPath))
            {
                HotkeyWindow.SendIpcMessage("SWITCH|" + options.SwitchPath);
            }
            else if (options.Restore)
            {
                HotkeyWindow.SendIpcMessage("RESTORE");
            }
            else
            {
                HotkeyWindow.SendIpcMessage("SHOW");
            }
        }

        public static string ResolveProjectRoot()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string folderName = Path.GetFileName(exeDir);
            if (string.Equals(folderName, "build", StringComparison.OrdinalIgnoreCase))
            {
                var parent = Directory.GetParent(exeDir);
                if (parent != null)
                {
                    return parent.FullName;
                }
            }
            return exeDir;
        }
    }
}
