using System;
using Microsoft.Win32;

namespace DesktopFolderSwitcher.Win32
{
    public static class ContextMenuRegistry
    {
        private const string FolderShellKey = @"Software\Classes\Directory\shell\DesktopFolderSwitcher";
        private const string BackgroundShellKey = @"Software\Classes\Directory\Background\shell\DesktopFolderSwitcher";
        private const string MenuLabel = "设为临时桌面";

        public static bool IsInstalled()
        {
            using (var k1 = Registry.CurrentUser.OpenSubKey(FolderShellKey, false))
            using (var k2 = Registry.CurrentUser.OpenSubKey(BackgroundShellKey, false))
            {
                return k1 != null && k2 != null;
            }
        }

        public static void Install(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath))
            {
                throw new ArgumentException("exePath cannot be empty.");
            }

            WriteMenuEntry(FolderShellKey, exePath, "%1");
            WriteMenuEntry(BackgroundShellKey, exePath, "%V");
        }

        public static void Uninstall()
        {
            DeleteKeySafe(FolderShellKey);
            DeleteKeySafe(BackgroundShellKey);
        }

        private static void WriteMenuEntry(string subKeyPath, string exePath, string pathToken)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(subKeyPath))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Failed to create registry key: HKCU\\" + subKeyPath);
                }
                key.SetValue(string.Empty, MenuLabel, RegistryValueKind.String);
                key.SetValue("Icon", exePath, RegistryValueKind.String);
            }

            using (var cmdKey = Registry.CurrentUser.CreateSubKey(subKeyPath + @"\command"))
            {
                if (cmdKey == null)
                {
                    throw new InvalidOperationException("Failed to create command key: HKCU\\" + subKeyPath + @"\command");
                }
                string command = string.Format("\"{0}\" --switch \"{1}\"", exePath, pathToken);
                cmdKey.SetValue(string.Empty, command, RegistryValueKind.String);
            }
        }

        private static void DeleteKeySafe(string subKeyPath)
        {
            using (var existing = Registry.CurrentUser.OpenSubKey(subKeyPath, false))
            {
                if (existing != null)
                {
                    Registry.CurrentUser.DeleteSubKeyTree(subKeyPath, false);
                }
            }
        }
    }
}
