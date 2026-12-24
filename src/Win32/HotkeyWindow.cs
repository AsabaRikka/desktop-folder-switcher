using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DesktopFolderSwitcher.Win32
{
    public sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        public const string WindowTitle = "DesktopFolderSwitcher_MsgWindow_v1";

        private const int WM_HOTKEY = 0x0312;
        private const int WM_COPYDATA = 0x004A;
        private const int HotkeyId = 0x4453;

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        private bool _hotkeyRegistered;
        private bool _disposed;

        public event Action HotkeyPressed;
        public event Action<string> IpcMessageReceived;

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref COPYDATASTRUCT lParam);

        public HotkeyWindow()
        {
            var cp = new CreateParams();
            cp.Caption = WindowTitle;
            CreateHandle(cp);
        }

        public bool RegisterHotkeyString(string hotkeyText)
        {
            UnregisterCurrentHotkey();

            uint modifiers;
            Keys key;
            if (!TryParseHotkey(hotkeyText, out modifiers, out key))
            {
                return false;
            }

            _hotkeyRegistered = RegisterHotKey(Handle, HotkeyId, modifiers | MOD_NOREPEAT, (uint)key);
            return _hotkeyRegistered;
        }

        public void UnregisterCurrentHotkey()
        {
            if (_hotkeyRegistered && Handle != IntPtr.Zero)
            {
                UnregisterHotKey(Handle, HotkeyId);
                _hotkeyRegistered = false;
            }
        }

        public static bool TryParseHotkey(string hotkeyText, out uint modifiers, out Keys key)
        {
            modifiers = 0;
            key = Keys.None;
            if (string.IsNullOrWhiteSpace(hotkeyText))
            {
                return false;
            }

            var parts = hotkeyText.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                var token = parts[i].Trim();
                if (string.Equals(token, "Ctrl", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(token, "Control", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= MOD_CONTROL;
                }
                else if (string.Equals(token, "Alt", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= MOD_ALT;
                }
                else if (string.Equals(token, "Shift", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= MOD_SHIFT;
                }
                else if (string.Equals(token, "Win", StringComparison.OrdinalIgnoreCase))
                {
                    modifiers |= MOD_WIN;
                }
                else
                {
                    Keys parsed;
                    if (!Enum.TryParse(token, true, out parsed) || parsed == Keys.None)
                    {
                        return false;
                    }
                    key = parsed;
                }
            }

            return modifiers != 0 && key != Keys.None;
        }

        public static bool SendIpcMessage(string message)
        {
            IntPtr target = FindWindow(null, WindowTitle);
            if (target == IntPtr.Zero)
            {
                return false;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(message ?? string.Empty);
            IntPtr ptr = Marshal.AllocHGlobal(bytes.Length + 1);
            try
            {
                Marshal.Copy(bytes, 0, ptr, bytes.Length);
                Marshal.WriteByte(ptr, bytes.Length, 0);

                var cds = new COPYDATASTRUCT();
                cds.dwData = new IntPtr(1);
                cds.cbData = bytes.Length;
                cds.lpData = ptr;
                SendMessage(target, WM_COPYDATA, IntPtr.Zero, ref cds);
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                var handler = HotkeyPressed;
                if (handler != null)
                {
                    handler();
                }
                return;
            }

            if (m.Msg == WM_COPYDATA)
            {
                var cds = (COPYDATASTRUCT)Marshal.PtrToStructure(m.LParam, typeof(COPYDATASTRUCT));
                if (cds.cbData > 0 && cds.lpData != IntPtr.Zero)
                {
                    byte[] buffer = new byte[cds.cbData];
                    Marshal.Copy(cds.lpData, buffer, 0, cds.cbData);
                    string text = Encoding.UTF8.GetString(buffer);
                    var handler = IpcMessageReceived;
                    if (handler != null)
                    {
                        handler(text);
                    }
                }
                m.Result = new IntPtr(1);
                return;
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            UnregisterCurrentHotkey();
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }
}
