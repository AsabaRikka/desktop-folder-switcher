using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Models;
using DesktopFolderSwitcher.Storage;
using DesktopFolderSwitcher.UI.Controls;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.UI
{
    public sealed class QuickSwitchForm : Form
    {
        private const int CS_DROPSHADOW = 0x00020000;

        private readonly DesktopSwitcherService _service;
        private readonly Action<string> _onSwitchRequested;
        private readonly Action _onHotkeyChanged;
        private readonly Action _onExitRequested;

        private readonly PopoverHeaderBar _headerBar;
        private readonly SegmentedTabs _tabs;
        private readonly FolderCardList _cardList;
        private readonly VirtualDesktopPanel _virtualDesktopPanel;
        private readonly SettingsPanel _settingsPanel;
        private readonly PopoverFooterBar _footerBar;
        private readonly Label _toastLabel;

        private bool _suppressAutoHide;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        public QuickSwitchForm(
            DesktopSwitcherService service,
            Action<string> onSwitchRequested,
            Action onHotkeyChanged,
            Action onExitRequested)
        {
            _service = service;
            _onSwitchRequested = onSwitchRequested;
            _onHotkeyChanged = onHotkeyChanged;
            _onExitRequested = onExitRequested;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(380, 540);
            BackColor = ThemePalette.Surface;
            Font = ThemePalette.CreateFont(9.5f, FontStyle.Regular);

            _headerBar = new PopoverHeaderBar();
            _headerBar.SettingsClicked += delegate { _tabs.SelectedIndex = _tabs.SelectedIndex == 2 ? 0 : 2; };

            _tabs = new SegmentedTabs("目录", "虚拟桌面", "设置");
            _tabs.SelectedIndexChanged += OnTabChanged;

            _cardList = new FolderCardList();
            _cardList.ItemActivated += OnCardActivated;
            _cardList.ItemRemoveRequested += OnCardRemoveRequested;

            _virtualDesktopPanel = new VirtualDesktopPanel(_service, PickFolder, ShowInlineToast);
            _virtualDesktopPanel.Visible = false;

            _settingsPanel = new SettingsPanel(_service, _onHotkeyChanged, ShowInlineToast);
            _settingsPanel.Visible = false;

            _toastLabel = new Label();
            _toastLabel.Font = ThemePalette.CreateFont(8f, FontStyle.Regular);
            _toastLabel.ForeColor = ThemePalette.AccentBlue;
            _toastLabel.BackColor = ThemePalette.Surface;
            _toastLabel.TextAlign = ContentAlignment.MiddleCenter;
            _toastLabel.Visible = false;

            _footerBar = new PopoverFooterBar();
            _footerBar.RestoreOnExitChanged += OnRestoreOnExitChanged;
            _footerBar.BrowseClicked += BrowseTemporaryFolder;
            _footerBar.ExitClicked += delegate
            {
                Hide();
                if (_onExitRequested != null) _onExitRequested();
            };

            Controls.AddRange(new Control[] { _headerBar, _tabs, _cardList, _virtualDesktopPanel, _settingsPanel, _toastLabel, _footerBar });

            KeyDown += OnFormKeyDown;
            Deactivate += OnFormDeactivate;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiLayout();
            WindowStyleApi.ApplyModernWindowChrome(Handle, ThemePalette.Border);
        }

        private void ApplyDpiLayout()
        {
            float s = WindowStyleApi.GetDpiScaleForWindow(Handle);
            int w = ScalePx(380, s);
            int h = ScalePx(540, s);
            ClientSize = new Size(w, h);

            int padX = ScalePx(14, s);
            _headerBar.SetBounds(1, 1, w - 2, ScalePx(50, s));
            _tabs.SetBounds(padX, ScalePx(54, s), w - padX * 2, ScalePx(36, s));

            int contentTop = ScalePx(100, s);
            int contentHeight = ScalePx(330, s);
            _cardList.SetBounds(1, contentTop, w - 2, contentHeight);
            _virtualDesktopPanel.SetBounds(1, contentTop, w - 2, contentHeight);
            _virtualDesktopPanel.ApplyDpiLayout(s);
            _settingsPanel.SetBounds(1, contentTop, w - 2, contentHeight);
            _settingsPanel.ApplyDpiLayout(s);

            _toastLabel.SetBounds(padX, ScalePx(432, s), w - padX * 2, ScalePx(18, s));
            _footerBar.SetBounds(1, ScalePx(452, s), w - 2, h - ScalePx(452, s) - 1);
        }

        private static int ScalePx(int logicalPx, float scale)
        {
            return (int)Math.Round(logicalPx * scale);
        }

        public void ShowPopover(bool openSettingsTab)
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
            }
            _tabs.SelectedIndex = openSettingsTab ? 2 : 0;
            _toastLabel.Visible = false;
            RefreshData();
            PositionNearTray();

            if (!Visible)
            {
                Show();
            }
            Activate();
            _cardList.Focus();
        }

        public void RefreshData()
        {
            _footerBar.SetRestoreOnExit(_service.Config.RestoreOnExit);
            _virtualDesktopPanel.RefreshList();
            _settingsPanel.RefreshState();
            BuildFolderCards();
            Invalidate();
        }

        private void PositionNearTray()
        {
            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            int margin = 12;
            int x = workArea.Right - Width - margin;
            int y = workArea.Bottom - Height - margin;
            Location = new Point(Math.Max(workArea.Left, x), Math.Max(workArea.Top, y));
        }

        private void BuildFolderCards()
        {
            string current = _service.GetCurrentDesktopPath();
            string defaultPath = ConfigStore.NormalizePath(_service.Config.DefaultDesktopPath);
            bool isDefaultActive = _service.IsUsingDefaultDesktop();

            var items = new List<FolderCardItem>();
            items.Add(new FolderCardItem
            {
                Title = "默认桌面",
                Subtitle = string.Format("{0} · {1}", defaultPath, isDefaultActive ? "当前桌面" : "一键还原"),
                FolderPath = defaultPath,
                IsActive = isDefaultActive,
                Kind = FolderCardKind.DefaultDesktop
            });

            bool currentInFavorites = isDefaultActive;
            for (int i = 0; i < _service.Config.Favorites.Count; i++)
            {
                FavoriteFolder fav = _service.Config.Favorites[i];
                if (fav == null || string.IsNullOrWhiteSpace(fav.Path))
                {
                    continue;
                }
                string norm = ConfigStore.NormalizePath(fav.Path);
                bool active = string.Equals(current, norm, StringComparison.OrdinalIgnoreCase);
                if (active)
                {
                    currentInFavorites = true;
                }
                items.Add(new FolderCardItem
                {
                    Title = string.IsNullOrWhiteSpace(fav.Name) ? Path.GetFileName(norm) : fav.Name,
                    Subtitle = active ? norm + " · 当前桌面" : norm,
                    FolderPath = norm,
                    IsActive = active,
                    Kind = FolderCardKind.Favorite
                });
            }

            if (!currentInFavorites && !string.IsNullOrWhiteSpace(current))
            {
                items.Insert(1, new FolderCardItem
                {
                    Title = Path.GetFileName(current),
                    Subtitle = current + " · 临时桌面",
                    FolderPath = current,
                    IsActive = true,
                    Kind = FolderCardKind.ActiveTemporary
                });
            }

            items.Add(new FolderCardItem
            {
                Title = "添加常用目录",
                Subtitle = "固定文件夹到快速切换列表...",
                FolderPath = string.Empty,
                IsActive = false,
                Kind = FolderCardKind.AddAction
            });

            _cardList.SetItems(items);
        }

        private void OnTabChanged(int index)
        {
            _headerBar.SettingsActive = index == 2;
            _cardList.Visible = index == 0;
            _virtualDesktopPanel.Visible = index == 1;
            _settingsPanel.Visible = index == 2;
            if (index == 1) _virtualDesktopPanel.RefreshList();
            else if (index == 2) _settingsPanel.RefreshState();
            Invalidate();
        }

        private void OnCardActivated(FolderCardItem item)
        {
            if (item.Kind == FolderCardKind.AddAction)
            {
                AddFavoriteFolder();
                return;
            }
            if (!string.IsNullOrWhiteSpace(item.FolderPath))
            {
                Hide();
                if (_onSwitchRequested != null)
                {
                    _onSwitchRequested(item.FolderPath);
                }
            }
        }

        private void OnCardRemoveRequested(FolderCardItem item)
        {
            for (int i = _service.Config.Favorites.Count - 1; i >= 0; i--)
            {
                string favPath = ConfigStore.NormalizePath(_service.Config.Favorites[i].Path);
                if (string.Equals(favPath, item.FolderPath, StringComparison.OrdinalIgnoreCase))
                {
                    _service.Config.Favorites.RemoveAt(i);
                }
            }
            _service.SaveConfig();
            RefreshData();
        }

        private void AddFavoriteFolder()
        {
            string selected = PickFolder("选择要固定到常用列表的文件夹");
            if (string.IsNullOrWhiteSpace(selected))
            {
                return;
            }
            string name = Path.GetFileName(selected.TrimEnd(Path.DirectorySeparatorChar));
            _service.AddOrUpdateFavorite(string.IsNullOrWhiteSpace(name) ? selected : name, selected);
            RefreshData();
            ShowInlineToast("已添加常用目录: " + name, false);
        }

        private void BrowseTemporaryFolder()
        {
            string selected = PickFolder("选择要临时设为桌面的文件夹");
            if (string.IsNullOrWhiteSpace(selected))
            {
                return;
            }
            Hide();
            if (_onSwitchRequested != null)
            {
                _onSwitchRequested(selected);
            }
        }

        private string PickFolder(string description)
        {
            _suppressAutoHide = true;
            try
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = description;
                    dlg.SelectedPath = _service.GetCurrentDesktopPath();
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        return dlg.SelectedPath;
                    }
                    return null;
                }
            }
            finally
            {
                _suppressAutoHide = false;
                if (Visible)
                {
                    Activate();
                }
            }
        }

        private void OnRestoreOnExitChanged(bool enabled)
        {
            _service.Config.RestoreOnExit = enabled;
            _service.SaveConfig();
            ShowInlineToast(enabled ? "退出时将自动还原默认桌面" : "退出时保持当前桌面", false);
        }

        private void ShowInlineToast(string text, bool isError)
        {
            _toastLabel.ForeColor = isError ? ThemePalette.DangerRed : ThemePalette.AccentBlue;
            _toastLabel.Text = text;
            _toastLabel.Visible = !string.IsNullOrWhiteSpace(text);
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Hide();
                e.Handled = true;
            }
            else if (_tabs.SelectedIndex == 0 && e.KeyCode == Keys.Down)
            {
                _cardList.MoveFocus(1);
                e.Handled = true;
            }
            else if (_tabs.SelectedIndex == 0 && e.KeyCode == Keys.Up)
            {
                _cardList.MoveFocus(-1);
                e.Handled = true;
            }
            else if (_tabs.SelectedIndex == 0 && e.KeyCode == Keys.Enter)
            {
                _cardList.ActivateFocused();
                e.Handled = true;
            }
        }

        private void OnFormDeactivate(object sender, EventArgs e)
        {
            if (!_suppressAutoHide)
            {
                Hide();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var borderPen = new Pen(ThemePalette.Border, 1f))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            }
        }
    }
}
