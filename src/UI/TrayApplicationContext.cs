using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Models;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.UI
{
    public sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly DesktopSwitcherService _service;
        private readonly AppLogger _logger;
        private readonly NotifyIcon _trayIcon;
        private readonly HotkeyWindow _hotkeyWindow;
        private readonly VirtualDesktopWatcher _vdWatcher;
        private readonly SynchronizationContext _uiContext;
        private readonly ContextMenuStrip _menu;

        private Icon _currentIcon;
        private QuickSwitchForm _popoverForm;
        private bool _exiting;
        private int _vdDebounceSeq;

        public TrayApplicationContext(
            DesktopSwitcherService service,
            AppLogger logger,
            CommandLineOptions startupOptions)
        {
            _service = service;
            _logger = logger;

            _menu = new ContextMenuStrip();
            _trayIcon = new NotifyIcon();
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += OnTrayMouseClick;

            _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            _hotkeyWindow = new HotkeyWindow();
            _hotkeyWindow.HotkeyPressed += ShowQuickSwitch;
            _hotkeyWindow.IpcMessageReceived += HandleIpcMessage;

            _vdWatcher = new VirtualDesktopWatcher();
            _vdWatcher.CurrentDesktopChanged += OnVirtualDesktopChangedBackground;
            _vdWatcher.DesktopListChanged += OnVirtualDesktopListChangedBackground;
            _vdWatcher.Start();

            _service.DesktopStateChanged += OnDesktopStateChangedAnyThread;
            SystemEvents.SessionEnding += OnSessionEnding;

            RegisterConfiguredHotkey();
            RefreshTrayState();

            ApplyStartupOptions(startupOptions);
        }

        private void ApplyStartupOptions(CommandLineOptions options)
        {
            if (options == null)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(options.SwitchPath))
            {
                ExecuteSwitch(options.SwitchPath);
            }
            else if (options.Restore)
            {
                ExecuteRestoreDefault();
            }
            else if (options.ShowQuickSwitch)
            {
                ShowQuickSwitch();
            }
        }

        private void RegisterConfiguredHotkey()
        {
            bool ok = _hotkeyWindow.RegisterHotkeyString(_service.Config.Hotkey);
            if (!ok)
            {
                _logger.Warn("Failed to register hotkey: " + _service.Config.Hotkey);
                ShowBalloon("快捷键注册失败", "未能注册 " + _service.Config.Hotkey + "，可能被其他程序占用。", ToolTipIcon.Warning);
            }
            else
            {
                _logger.Info("Registered hotkey: " + _service.Config.Hotkey);
            }
        }

        private void OnDesktopStateChangedAnyThread()
        {
            _uiContext.Post(delegate
            {
                if (!_exiting)
                {
                    RefreshTrayState();
                }
            }, null);
        }

        private void OnVirtualDesktopChangedBackground(string newDesktopId)
        {
            int seq = Interlocked.Increment(ref _vdDebounceSeq);
            ThreadPool.QueueUserWorkItem(delegate
            {
                Thread.Sleep(120);
                if (_exiting || seq != Thread.VolatileRead(ref _vdDebounceSeq))
                {
                    return;
                }
                var result = _service.HandleVirtualDesktopChanged(newDesktopId);
                _uiContext.Post(delegate
                {
                    if (_exiting)
                    {
                        return;
                    }
                    if (result != null && !result.Success)
                    {
                        ShowBalloon("虚拟桌面联动失败", result.Message, ToolTipIcon.Warning);
                    }
                    if (_popoverForm != null && !_popoverForm.IsDisposed && _popoverForm.Visible)
                    {
                        _popoverForm.RefreshData();
                    }
                }, null);
            });
        }

        private void OnVirtualDesktopListChangedBackground()
        {
            _uiContext.Post(delegate
            {
                if (_popoverForm != null && !_popoverForm.IsDisposed && _popoverForm.Visible)
                {
                    _popoverForm.RefreshData();
                }
            }, null);
        }

        private void HandleIpcMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }
            _logger.Info("IPC received: " + message);
            if (message.StartsWith("SWITCH|", StringComparison.OrdinalIgnoreCase))
            {
                string path = message.Substring("SWITCH|".Length);
                ExecuteSwitch(path);
            }
            else if (string.Equals(message, "RESTORE", StringComparison.OrdinalIgnoreCase))
            {
                ExecuteRestoreDefault();
            }
            else if (string.Equals(message, "SHOW", StringComparison.OrdinalIgnoreCase))
            {
                ShowQuickSwitch();
            }
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowQuickSwitch();
            }
        }

        private void ShowQuickSwitch()
        {
            ShowPopover(false, true);
        }

        private void ShowManager()
        {
            ShowPopover(true, false);
        }

        private void ShowPopover(bool openSettingsTab, bool toggleIfVisible)
        {
            if (_popoverForm == null || _popoverForm.IsDisposed)
            {
                _popoverForm = new QuickSwitchForm(
                    _service,
                    ExecuteSwitch,
                    RegisterConfiguredHotkey,
                    ExitAndCleanup);
            }
            if (toggleIfVisible && _popoverForm.Visible)
            {
                _popoverForm.Hide();
                return;
            }
            _popoverForm.ShowPopover(openSettingsTab);
        }

        private void ExecuteSwitch(string targetPath)
        {
            RunSwitchAsync(delegate { return _service.SwitchTo(targetPath); }, "桌面已切换", "切换失败", true);
        }

        private void ExecuteRestoreDefault()
        {
            RunSwitchAsync(delegate { return _service.RestoreDefaultDesktop(); }, "已还原默认桌面", "还原失败", false);
        }

        private void RunSwitchAsync(Func<SwitchResult> action, string okTitle, string failTitle, bool includeIconCount)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                var result = action();
                _uiContext.Post(delegate
                {
                    if (_exiting || result == null) return;
                    if (result.Success)
                    {
                        string detail = includeIconCount && result.RestoredIconCount > 0
                            ? string.Format("{0}\n已恢复 {1} 个图标位置", result.ActivePath, result.RestoredIconCount)
                            : result.ActivePath;
                        ShowBalloon(okTitle, detail, ToolTipIcon.Info);
                    }
                    else
                    {
                        ShowBalloon(failTitle, result.Message, ToolTipIcon.Error);
                    }
                }, null);
            });
        }

        private void RefreshTrayState()
        {
            bool isDefault = _service.IsUsingDefaultDesktop();
            string current = _service.GetCurrentDesktopPath();

            Icon nextIcon = TrayIconFactory.CreateTrayIcon(!isDefault);
            _trayIcon.Icon = nextIcon;
            if (_currentIcon != null)
            {
                _currentIcon.Dispose();
            }
            _currentIcon = nextIcon;

            string tip = string.Format("桌面切换器 ({0}): {1}", isDefault ? "默认" : "临时", Path.GetFileName(current));
            if (tip.Length > 63)
            {
                tip = tip.Substring(0, 60) + "...";
            }
            _trayIcon.Text = tip;

            RebuildMenu(current, isDefault);
        }

        private void RebuildMenu(string currentPath, bool isDefault)
        {
            _menu.Items.Clear();

            var header = new ToolStripMenuItem("当前: " + currentPath);
            header.Enabled = false;
            _menu.Items.Add(header);
            _menu.Items.Add(new ToolStripSeparator());

            var quickItem = new ToolStripMenuItem(string.Format("快速切换 ({0})", _service.Config.Hotkey));
            quickItem.Click += delegate { ShowQuickSwitch(); };
            _menu.Items.Add(quickItem);

            var browseItem = new ToolStripMenuItem("临时选择任意文件夹...");
            browseItem.Click += OnBrowseMenuClicked;
            _menu.Items.Add(browseItem);

            var restoreItem = new ToolStripMenuItem("还原默认桌面");
            restoreItem.Enabled = !isDefault;
            restoreItem.Click += delegate { ExecuteRestoreDefault(); };
            _menu.Items.Add(restoreItem);

            var restoreLayoutItem = new ToolStripMenuItem("恢复当前桌面图标布局");
            restoreLayoutItem.Click += delegate
            {
                RunSwitchAsync(delegate { return _service.RestoreSavedLayoutForCurrentDesktop(); }, "已恢复图标布局", "无法恢复布局", false);
            };
            _menu.Items.Add(restoreLayoutItem);

            if (_service.Config.Favorites.Count > 0)
            {
                _menu.Items.Add(new ToolStripSeparator());
                for (int i = 0; i < _service.Config.Favorites.Count; i++)
                {
                    FavoriteFolder fav = _service.Config.Favorites[i];
                    string targetPath = fav.Path;
                    var item = new ToolStripMenuItem(string.IsNullOrWhiteSpace(fav.Name) ? fav.Path : fav.Name);
                    item.Checked = string.Equals(currentPath, fav.Path, StringComparison.OrdinalIgnoreCase);
                    item.Click += delegate { ExecuteSwitch(targetPath); };
                    _menu.Items.Add(item);
                }
            }

            _menu.Items.Add(new ToolStripSeparator());

            var restoreToggle = new ToolStripMenuItem("退出时自动还原默认桌面");
            restoreToggle.Checked = _service.Config.RestoreOnExit;
            restoreToggle.Click += delegate
            {
                _service.Config.RestoreOnExit = !_service.Config.RestoreOnExit;
                _service.SaveConfig();
            };
            _menu.Items.Add(restoreToggle);

            var manageItem = new ToolStripMenuItem("管理常用目录与设置...");
            manageItem.Click += delegate { ShowManager(); };
            _menu.Items.Add(manageItem);

            _menu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { ExitAndCleanup(); };
            _menu.Items.Add(exitItem);
        }

        private void OnBrowseMenuClicked(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择要临时设为桌面的文件夹";
                dlg.SelectedPath = _service.GetCurrentDesktopPath();
                if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    ExecuteSwitch(dlg.SelectedPath);
                }
            }
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            RestoreDefaultIfConfigured();
        }

        private void RestoreDefaultIfConfigured()
        {
            if (_service.Config.RestoreOnExit && !_service.IsUsingDefaultDesktop())
            {
                _logger.Info("Auto-restoring default desktop on exit.");
                _service.RestoreDefaultDesktop();
            }
        }

        private void ShowBalloon(string title, string text, ToolTipIcon icon)
        {
            _trayIcon.BalloonTipTitle = title;
            _trayIcon.BalloonTipText = text;
            _trayIcon.BalloonTipIcon = icon;
            _trayIcon.ShowBalloonTip(2500);
        }

        private void ExitAndCleanup()
        {
            if (_exiting)
            {
                return;
            }
            _exiting = true;
            RestoreDefaultIfConfigured();
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.SessionEnding -= OnSessionEnding;
                _service.DesktopStateChanged -= OnDesktopStateChangedAnyThread;
                _vdWatcher.Dispose();
                _hotkeyWindow.Dispose();
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                if (_popoverForm != null && !_popoverForm.IsDisposed)
                {
                    _popoverForm.Dispose();
                }
                if (_currentIcon != null)
                {
                    _currentIcon.Dispose();
                }
                _menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
