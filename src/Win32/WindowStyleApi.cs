using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace DesktopFolderSwitcher.Win32
{
    public static class WindowStyleApi
    {
        private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWCP_ROUND = 2;
        private const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
        private const uint SPI_SETCLIENTAREAANIMATION = 0x1043;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(
            uint uiAction,
            uint uiParam,
            ref bool pvParam,
            uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(
            uint uiAction,
            uint uiParam,
            IntPtr pvParam,
            uint fWinIni);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int dwAttribute,
            ref int pvAttribute,
            int cbAttribute);

        public static void EnableHighDpiAwareness()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                {
                    return;
                }
            }
            catch
            {
                // Older Windows versions fall back to SetProcessDPIAware.
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // Ignore if already configured by manifest.
            }
        }

        public static float GetDpiScaleForWindow(IntPtr hwnd)
        {
            try
            {
                uint dpi = hwnd != IntPtr.Zero ? GetDpiForWindow(hwnd) : GetDpiForSystem();
                if (dpi >= 96)
                {
                    return dpi / 96f;
                }
            }
            catch
            {
                // Fall back to GDI+ Graphics DPI on older Windows builds.
            }

            try
            {
                using (var g = Graphics.FromHwnd(hwnd))
                {
                    return g.DpiY > 0 ? g.DpiY / 96f : 1f;
                }
            }
            catch
            {
                return 1f;
            }
        }

        public static bool GetClientAreaAnimation()
        {
            bool enabled = true;
            try
            {
                SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, ref enabled, 0);
            }
            catch
            {
                return true;
            }
            return enabled;
        }

        public static bool SetClientAreaAnimation(bool enabled)
        {
            try
            {
                return SystemParametersInfo(
                    SPI_SETCLIENTAREAANIMATION,
                    0,
                    enabled ? new IntPtr(1) : IntPtr.Zero,
                    SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            }
            catch
            {
                return false;
            }
        }

        public static void ApplyModernWindowChrome(IntPtr hwnd, Color borderColor)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            try
            {
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));

                int colorRef = (borderColor.B << 16) | (borderColor.G << 8) | borderColor.R;
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
            }
            catch
            {
                // Graceful no-op on Windows 10 where DWMWA_WINDOW_CORNER_PREFERENCE is unsupported.
            }
        }
    }
}
