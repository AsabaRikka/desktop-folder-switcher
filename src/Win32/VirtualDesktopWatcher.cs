using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace DesktopFolderSwitcher.Win32
{
    public sealed class VirtualDesktopInfo
    {
        public string Id { get; set; }
        public int Index { get; set; }
        public string Name { get; set; }
        public bool IsCurrent { get; set; }
    }

    public sealed class VirtualDesktopWatcher : IDisposable
    {
        private const string VirtualDesktopsKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";
        private static readonly UIntPtr HKEY_CURRENT_USER = new UIntPtr(0x80000001u);
        private const int KEY_NOTIFY = 0x0010;
        private const int KEY_QUERY_VALUE = 0x0001;
        private const uint REG_NOTIFY_CHANGE_NAME = 0x00000001;
        private const uint REG_NOTIFY_CHANGE_LAST_SET = 0x00000004;

        private readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);
        private Thread _workerThread;
        private string _lastDesktopId;
        private bool _disposed;

        public event Action<string> CurrentDesktopChanged;
        public event Action DesktopListChanged;

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegOpenKeyExW(
            UIntPtr hKey,
            string lpSubKey,
            uint ulOptions,
            int samDesired,
            out IntPtr phkResult);

        [DllImport("advapi32.dll")]
        private static extern int RegNotifyChangeKeyValue(
            IntPtr hKey,
            bool bWatchSubtree,
            uint dwNotifyFilter,
            IntPtr hEvent,
            bool fAsynchronous);

        [DllImport("advapi32.dll")]
        private static extern int RegCloseKey(IntPtr hKey);

        public static string GetCurrentVirtualDesktopId()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(VirtualDesktopsKeyPath, false))
            {
                if (key == null)
                {
                    return string.Empty;
                }
                var raw = key.GetValue("CurrentVirtualDesktop") as byte[];
                if (raw == null || raw.Length < 16)
                {
                    return string.Empty;
                }
                return ParseGuidAt(raw, 0);
            }
        }

        public static List<VirtualDesktopInfo> GetVirtualDesktops()
        {
            var result = new List<VirtualDesktopInfo>();
            using (var key = Registry.CurrentUser.OpenSubKey(VirtualDesktopsKeyPath, false))
            {
                if (key == null)
                {
                    return result;
                }

                string currentId = string.Empty;
                var currentRaw = key.GetValue("CurrentVirtualDesktop") as byte[];
                if (currentRaw != null && currentRaw.Length >= 16)
                {
                    currentId = ParseGuidAt(currentRaw, 0);
                }

                var idsRaw = key.GetValue("VirtualDesktopIDs") as byte[];
                if (idsRaw == null || idsRaw.Length < 16)
                {
                    return result;
                }

                int count = idsRaw.Length / 16;
                for (int i = 0; i < count; i++)
                {
                    string id = ParseGuidAt(idsRaw, i * 16);
                    string customName = ReadDesktopName(key, id);
                    string displayName = string.IsNullOrWhiteSpace(customName)
                        ? string.Format("桌面 {0}", i + 1)
                        : customName.Trim();

                    result.Add(new VirtualDesktopInfo
                    {
                        Id = id,
                        Index = i + 1,
                        Name = displayName,
                        IsCurrent = string.Equals(id, currentId, StringComparison.OrdinalIgnoreCase)
                    });
                }
            }
            return result;
        }

        public void Start()
        {
            if (_workerThread != null)
            {
                return;
            }
            _lastDesktopId = GetCurrentVirtualDesktopId();
            _workerThread = new Thread(WatchLoop);
            _workerThread.IsBackground = true;
            _workerThread.Name = "VirtualDesktopWatcher";
            _workerThread.Start();
        }

        private void WatchLoop()
        {
            IntPtr hKey;
            int openResult = RegOpenKeyExW(
                HKEY_CURRENT_USER,
                VirtualDesktopsKeyPath,
                0,
                KEY_NOTIFY | KEY_QUERY_VALUE,
                out hKey);
            if (openResult != 0 || hKey == IntPtr.Zero)
            {
                return;
            }

            using (var notifyEvent = new AutoResetEvent(false))
            {
                WaitHandle[] handles = new WaitHandle[] { _stopEvent, notifyEvent };
                try
                {
                    while (!_stopEvent.WaitOne(0))
                    {
                        int regErr = RegNotifyChangeKeyValue(
                            hKey,
                            true,
                            REG_NOTIFY_CHANGE_LAST_SET | REG_NOTIFY_CHANGE_NAME,
                            notifyEvent.SafeWaitHandle.DangerousGetHandle(),
                            true);
                        if (regErr != 0)
                        {
                            break;
                        }

                        int signaled = WaitHandle.WaitAny(handles);
                        if (signaled == 0)
                        {
                            break;
                        }

                        string nowId = GetCurrentVirtualDesktopId();
                        if (!string.IsNullOrEmpty(nowId) &&
                            !string.Equals(nowId, _lastDesktopId, StringComparison.OrdinalIgnoreCase))
                        {
                            _lastDesktopId = nowId;
                            var changed = CurrentDesktopChanged;
                            if (changed != null)
                            {
                                changed(nowId);
                            }
                        }
                        else
                        {
                            var listChanged = DesktopListChanged;
                            if (listChanged != null)
                            {
                                listChanged();
                            }
                        }
                    }
                }
                finally
                {
                    RegCloseKey(hKey);
                }
            }
        }

        private static string ReadDesktopName(RegistryKey parentKey, string bracedGuid)
        {
            try
            {
                using (var sub = parentKey.OpenSubKey(@"Desktops\" + bracedGuid, false))
                {
                    if (sub == null)
                    {
                        return string.Empty;
                    }
                    return sub.GetValue("Name") as string ?? string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ParseGuidAt(byte[] bytes, int offset)
        {
            byte[] slice = new byte[16];
            Buffer.BlockCopy(bytes, offset, slice, 0, 16);
            return new Guid(slice).ToString("B").ToUpperInvariant();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _stopEvent.Set();
            if (_workerThread != null && _workerThread.IsAlive)
            {
                _workerThread.Join(500);
            }
            _stopEvent.Dispose();
        }
    }
}
