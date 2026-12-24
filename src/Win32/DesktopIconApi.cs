using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using DesktopFolderSwitcher.Models;

namespace DesktopFolderSwitcher.Win32
{
    public static class DesktopIconApi
    {
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;

        private const uint WM_SETREDRAW = 0x000B;
        private const uint LVM_FIRST = 0x1000;
        private const uint LVM_GETITEMCOUNT = LVM_FIRST + 4;
        private const uint LVM_GETITEMPOSITION = LVM_FIRST + 16;
        private const uint LVM_SETITEMPOSITION32 = LVM_FIRST + 49;
        private const uint LVM_SETEXTENDEDLISTVIEWSTYLE = LVM_FIRST + 54;
        private const uint LVM_GETEXTENDEDLISTVIEWSTYLE = LVM_FIRST + 55;
        private const uint LVM_GETITEMTEXTW = LVM_FIRST + 115;
        private const uint LVIF_TEXT = 0x0001;
        private const uint LVS_EX_SNAPTOGRID = 0x00080000;

        private const int MaxTextChars = 260;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LVITEMW
        {
            public uint mask;
            public int iItem;
            public int iSubItem;
            public uint state;
            public uint stateMask;
            public IntPtr pszText;
            public int cchTextMax;
            public int iImage;
            public IntPtr lParam;
            public int iIndent;
            public int iGroupId;
            public uint cColumns;
            public IntPtr puColumns;
        }

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(
            IntPtr hProcess,
            IntPtr lpAddress,
            UIntPtr dwSize,
            uint flAllocationType,
            uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(
            IntPtr hProcess,
            IntPtr lpAddress,
            UIntPtr dwSize,
            uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            IntPtr lpBuffer,
            UIntPtr nSize,
            out UIntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            [Out] byte[] lpBuffer,
            UIntPtr nSize,
            out UIntPtr lpNumberOfBytesRead);

        public static List<IconPosition> CaptureIcons()
        {
            var result = new List<IconPosition>();
            IntPtr listView = DesktopPathApi.FindDesktopListViewHandle();
            if (listView == IntPtr.Zero)
            {
                return result;
            }

            int count = (int)SendMessage(listView, LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero);
            if (count <= 0)
            {
                return result;
            }

            uint processId;
            GetWindowThreadProcessId(listView, out processId);
            if (processId == 0)
            {
                return result;
            }

            IntPtr hProcess = OpenProcess(PROCESS_VM_OPERATION | PROCESS_VM_READ | PROCESS_VM_WRITE, false, processId);
            if (hProcess == IntPtr.Zero)
            {
                return result;
            }

            int lvItemSize = Marshal.SizeOf(typeof(LVITEMW));
            int textBytes = MaxTextChars * 2;
            int pointSize = Marshal.SizeOf(typeof(POINT));
            int totalBytes = lvItemSize + textBytes + pointSize;

            IntPtr remoteMem = IntPtr.Zero;
            IntPtr localLvItem = IntPtr.Zero;
            try
            {
                remoteMem = VirtualAllocEx(hProcess, IntPtr.Zero, new UIntPtr((uint)totalBytes), MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (remoteMem == IntPtr.Zero)
                {
                    return result;
                }

                IntPtr remoteText = IntPtr.Add(remoteMem, lvItemSize);
                IntPtr remotePoint = IntPtr.Add(remoteText, textBytes);
                localLvItem = Marshal.AllocHGlobal(lvItemSize);
                byte[] textBuf = new byte[textBytes];
                byte[] pointBuf = new byte[pointSize];

                for (int i = 0; i < count; i++)
                {
                    var item = new LVITEMW();
                    item.mask = LVIF_TEXT;
                    item.iItem = i;
                    item.iSubItem = 0;
                    item.pszText = remoteText;
                    item.cchTextMax = MaxTextChars;
                    Marshal.StructureToPtr(item, localLvItem, false);

                    UIntPtr written;
                    if (!WriteProcessMemory(hProcess, remoteMem, localLvItem, new UIntPtr((uint)lvItemSize), out written))
                    {
                        continue;
                    }

                    int chars = (int)SendMessage(listView, LVM_GETITEMTEXTW, new IntPtr(i), remoteMem);
                    UIntPtr readBytes;
                    if (chars <= 0 || !ReadProcessMemory(hProcess, remoteText, textBuf, new UIntPtr((uint)textBytes), out readBytes))
                    {
                        continue;
                    }

                    string name = Encoding.Unicode.GetString(textBuf, 0, Math.Min(chars * 2, textBytes)).TrimEnd('\0');
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }

                    SendMessage(listView, LVM_GETITEMPOSITION, new IntPtr(i), remotePoint);
                    if (!ReadProcessMemory(hProcess, remotePoint, pointBuf, new UIntPtr((uint)pointSize), out readBytes))
                    {
                        continue;
                    }

                    int x = BitConverter.ToInt32(pointBuf, 0);
                    int y = BitConverter.ToInt32(pointBuf, 4);
                    result.Add(new IconPosition(name, x, y));
                }
            }
            finally
            {
                if (localLvItem != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(localLvItem);
                }
                if (remoteMem != IntPtr.Zero)
                {
                    VirtualFreeEx(hProcess, remoteMem, UIntPtr.Zero, MEM_RELEASE);
                }
                CloseHandle(hProcess);
            }

            return result;
        }

        public static int RestoreIcons(IList<IconPosition> savedIcons)
        {
            if (savedIcons == null || savedIcons.Count == 0)
            {
                return 0;
            }

            var targetMap = new Dictionary<string, IconPosition>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < savedIcons.Count; i++)
            {
                var icon = savedIcons[i];
                if (icon != null && !string.IsNullOrEmpty(icon.Name) && !targetMap.ContainsKey(icon.Name))
                {
                    targetMap[icon.Name] = icon;
                }
            }

            IntPtr listView = DesktopPathApi.FindDesktopListViewHandle();
            if (listView == IntPtr.Zero)
            {
                return 0;
            }

            var currentIcons = CaptureIcons();
            if (currentIcons.Count == 0)
            {
                return 0;
            }

            uint processId;
            GetWindowThreadProcessId(listView, out processId);
            if (processId == 0)
            {
                return 0;
            }

            IntPtr hProcess = OpenProcess(PROCESS_VM_OPERATION | PROCESS_VM_READ | PROCESS_VM_WRITE, false, processId);
            if (hProcess == IntPtr.Zero)
            {
                return 0;
            }

            int pointSize = Marshal.SizeOf(typeof(POINT));
            IntPtr remotePoint = IntPtr.Zero;
            IntPtr localPoint = IntPtr.Zero;
            int restored = 0;

            long prevExStyle = SendMessage(listView, LVM_GETEXTENDEDLISTVIEWSTYLE, IntPtr.Zero, IntPtr.Zero).ToInt64();
            bool hadSnapToGrid = (prevExStyle & LVS_EX_SNAPTOGRID) != 0;

            SendMessage(listView, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            if (hadSnapToGrid)
            {
                SendMessage(listView, LVM_SETEXTENDEDLISTVIEWSTYLE, new IntPtr(LVS_EX_SNAPTOGRID), IntPtr.Zero);
            }

            try
            {
                remotePoint = VirtualAllocEx(hProcess, IntPtr.Zero, new UIntPtr((uint)pointSize), MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (remotePoint == IntPtr.Zero)
                {
                    return 0;
                }
                localPoint = Marshal.AllocHGlobal(pointSize);

                for (int i = 0; i < currentIcons.Count; i++)
                {
                    IconPosition target;
                    if (!targetMap.TryGetValue(currentIcons[i].Name, out target))
                    {
                        continue;
                    }

                    var pt = new POINT();
                    pt.X = target.X;
                    pt.Y = target.Y;
                    Marshal.StructureToPtr(pt, localPoint, false);

                    UIntPtr written;
                    if (WriteProcessMemory(hProcess, remotePoint, localPoint, new UIntPtr((uint)pointSize), out written))
                    {
                        SendMessage(listView, LVM_SETITEMPOSITION32, new IntPtr(i), remotePoint);
                        restored++;
                    }
                }
            }
            finally
            {
                if (localPoint != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(localPoint);
                }
                if (remotePoint != IntPtr.Zero)
                {
                    VirtualFreeEx(hProcess, remotePoint, UIntPtr.Zero, MEM_RELEASE);
                }
                CloseHandle(hProcess);

                if (hadSnapToGrid)
                {
                    SendMessage(listView, LVM_SETEXTENDEDLISTVIEWSTYLE, new IntPtr(LVS_EX_SNAPTOGRID), new IntPtr(LVS_EX_SNAPTOGRID));
                }
                SendMessage(listView, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
                InvalidateRect(listView, IntPtr.Zero, true);
            }

            return restored;
        }
    }
}
