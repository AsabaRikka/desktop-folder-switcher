using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace DesktopFolderSwitcher.Win32
{
    public static class DesktopPathApi
    {
        private static readonly Guid FolderIdDesktop = new Guid("B4BFCC3A-DB2C-424C-B029-7FE99A87C641");

        private const uint SHCNE_UPDATEDIR = 0x00001000;
        private const uint SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_IDLIST = 0x0000;
        private const uint SHCNF_PATHW = 0x0005;
        private const uint SHCNF_FLUSH = 0x1000;
        private const uint WM_COMMAND = 0x0111;
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;
        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);
        private static readonly IntPtr FCIDM_SHVIEW_REFRESH = new IntPtr(0x7103);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHGetKnownFolderPath(
            [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
            uint dwFlags,
            IntPtr hToken,
            out IntPtr ppszPath);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHSetKnownFolderPath(
            [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
            uint dwFlags,
            IntPtr hToken,
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(
            uint wEventId,
            uint uFlags,
            IntPtr dwItem1,
            IntPtr dwItem2);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(
            uint wEventId,
            uint uFlags,
            string dwItem1,
            IntPtr dwItem2);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string windowTitle);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint msg,
            UIntPtr wParam,
            string lParam,
            uint fuFlags,
            uint uTimeout,
            out UIntPtr lpdwResult);

        public static string GetCurrentDesktopPath()
        {
            IntPtr pPath = IntPtr.Zero;
            int hr = SHGetKnownFolderPath(FolderIdDesktop, 0, IntPtr.Zero, out pPath);
            if (hr != 0)
            {
                throw new Win32Exception(hr, string.Format("SHGetKnownFolderPath failed (HRESULT 0x{0:X8}).", hr));
            }
            try
            {
                return Marshal.PtrToStringUni(pPath) ?? string.Empty;
            }
            finally
            {
                if (pPath != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(pPath);
                }
            }
        }

        public static void SetDesktopPath(string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new ArgumentException("Target desktop path cannot be empty.");
            }
            string fullPath = Path.GetFullPath(targetPath.Trim());
            if (!Directory.Exists(fullPath))
            {
                throw new DirectoryNotFoundException("Target folder does not exist: " + fullPath);
            }

            string previousPath = GetCurrentDesktopPath();
            int hr = SHSetKnownFolderPath(FolderIdDesktop, 0, IntPtr.Zero, fullPath);
            if (hr != 0)
            {
                throw new Win32Exception(hr, string.Format("SHSetKnownFolderPath failed (HRESULT 0x{0:X8}).", hr));
            }

            RefreshDesktopView(previousPath, fullPath);
        }

        public static void RefreshDesktopView(string previousPath, string newPath)
        {
            if (!string.IsNullOrEmpty(previousPath))
            {
                SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, previousPath, IntPtr.Zero);
            }
            if (!string.IsNullOrEmpty(newPath))
            {
                SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, newPath, IntPtr.Zero);
            }
            SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST | SHCNF_FLUSH, IntPtr.Zero, IntPtr.Zero);

            UIntPtr unused;
            SendMessageTimeout(
                HWND_BROADCAST,
                WM_SETTINGCHANGE,
                UIntPtr.Zero,
                "Environment",
                SMTO_ABORTIFHUNG,
                500,
                out unused);

            IntPtr defView = FindDesktopDefViewHandle();
            if (defView != IntPtr.Zero)
            {
                SendMessage(defView, WM_COMMAND, FCIDM_SHVIEW_REFRESH, IntPtr.Zero);
            }
        }

        public static IntPtr FindDesktopDefViewHandle()
        {
            IntPtr progman = FindWindow("Progman", null);
            if (progman != IntPtr.Zero)
            {
                IntPtr defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defView != IntPtr.Zero)
                {
                    return defView;
                }
            }

            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr topHandle, IntPtr lParam)
            {
                IntPtr child = FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (child != IntPtr.Zero)
                {
                    found = child;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        public static IntPtr FindDesktopListViewHandle()
        {
            IntPtr defView = FindDesktopDefViewHandle();
            if (defView == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }
            return FindWindowEx(defView, IntPtr.Zero, "SysListView32", "FolderView");
        }
    }
}
