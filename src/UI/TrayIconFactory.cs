using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace DesktopFolderSwitcher.UI
{
    public static class TrayIconFactory
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon CreateTrayIcon(bool isTemporaryDesktop)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color backColor = isTemporaryDesktop
                    ? Color.FromArgb(234, 138, 22)
                    : Color.FromArgb(37, 118, 210);
                Color tabColor = isTemporaryDesktop
                    ? Color.FromArgb(201, 110, 10)
                    : Color.FromArgb(24, 90, 170);

                using (var tabBrush = new SolidBrush(tabColor))
                using (var bodyBrush = new SolidBrush(backColor))
                using (var accentBrush = new SolidBrush(Color.White))
                {
                    g.FillRectangle(tabBrush, 3, 5, 11, 5);
                    g.FillRectangle(bodyBrush, 2, 9, 28, 19);
                    g.FillRectangle(accentBrush, 7, 15, 18, 3);
                    g.FillRectangle(accentBrush, 7, 21, 11, 3);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
    }
}
