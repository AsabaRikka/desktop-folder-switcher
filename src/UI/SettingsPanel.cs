using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.UI.Controls;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.UI
{
    public sealed class SettingsPanel : Panel
    {
        private readonly DesktopSwitcherService _service;
        private readonly Action _onHotkeyChanged;
        private readonly Action<string, bool> _onStatusToast;

        private readonly ToggleSwitch _layoutToggle;
        private readonly ToggleSwitch _contextMenuToggle;
        private readonly TextBox _hotkeyBox;
        private readonly Label _hotkeyFeedback;
        private readonly Label _defaultPathValue;

        public SettingsPanel(
            DesktopSwitcherService service,
            Action onHotkeyChanged,
            Action<string, bool> onStatusToast)
        {
            _service = service;
            _onHotkeyChanged = onHotkeyChanged;
            _onStatusToast = onStatusToast;

            BackColor = ThemePalette.Surface;
            AutoScroll = true;
            Padding = new Padding(12, 6, 12, 8);

            var card1 = CreateRoundedCard(12, 6, 356, 114);
            _layoutToggle = new ToggleSwitch();
            AddToggleRow(card1, 0, "记忆图标布局", "切换前后自动保存并恢复坐标", _layoutToggle, OnLayoutToggleChanged);
            AddDivider(card1, 57);
            _contextMenuToggle = new ToggleSwitch();
            AddToggleRow(card1, 58, "文件夹右键菜单", "右键任意文件夹「设为临时桌面」", _contextMenuToggle, OnContextMenuToggleChanged);

            var card2 = CreateRoundedCard(12, 130, 356, 98);
            var hkTitle = new Label();
            hkTitle.Text = "全局呼出快捷键";
            hkTitle.Font = ThemePalette.CreateFont(9.5f, FontStyle.Bold);
            hkTitle.ForeColor = ThemePalette.TextPrimary;
            hkTitle.BackColor = ThemePalette.CardWhite;
            hkTitle.SetBounds(14, 12, 180, 22);

            _hotkeyBox = new TextBox();
            _hotkeyBox.Font = ThemePalette.CreateFont(9.5f, FontStyle.Regular);
            _hotkeyBox.BorderStyle = BorderStyle.FixedSingle;
            _hotkeyBox.SetBounds(14, 40, 226, 26);

            var applyBtn = new Button();
            applyBtn.Text = "应用";
            applyBtn.FlatStyle = FlatStyle.Flat;
            applyBtn.FlatAppearance.BorderSize = 0;
            applyBtn.BackColor = ThemePalette.AccentBlue;
            applyBtn.ForeColor = Color.White;
            applyBtn.Font = ThemePalette.CreateFont(9f, FontStyle.Bold);
            applyBtn.Cursor = Cursors.Hand;
            applyBtn.SetBounds(250, 39, 90, 28);
            applyBtn.Click += OnApplyHotkeyClicked;

            _hotkeyFeedback = new Label();
            _hotkeyFeedback.Font = ThemePalette.CreateFont(8f, FontStyle.Regular);
            _hotkeyFeedback.ForeColor = ThemePalette.TextSecondary;
            _hotkeyFeedback.BackColor = ThemePalette.CardWhite;
            _hotkeyFeedback.Text = "示例: Ctrl+Alt+D / Ctrl+Shift+D";
            _hotkeyFeedback.SetBounds(14, 72, 326, 18);

            card2.Controls.Add(hkTitle);
            card2.Controls.Add(_hotkeyBox);
            card2.Controls.Add(applyBtn);
            card2.Controls.Add(_hotkeyFeedback);

            var card3 = CreateRoundedCard(12, 238, 356, 74);
            var defTitle = new Label();
            defTitle.Text = "已锁定的默认桌面";
            defTitle.Font = ThemePalette.CreateFont(9.5f, FontStyle.Bold);
            defTitle.ForeColor = ThemePalette.TextPrimary;
            defTitle.BackColor = ThemePalette.CardWhite;
            defTitle.SetBounds(14, 12, 200, 22);

            _defaultPathValue = new Label();
            _defaultPathValue.Font = ThemePalette.CreateFont(8.5f, FontStyle.Regular);
            _defaultPathValue.ForeColor = ThemePalette.TextSecondary;
            _defaultPathValue.BackColor = ThemePalette.CardWhite;
            _defaultPathValue.AutoEllipsis = true;
            _defaultPathValue.SetBounds(14, 38, 328, 22);

            card3.Controls.Add(defTitle);
            card3.Controls.Add(_defaultPathValue);

            Controls.Add(card1);
            Controls.Add(card2);
            Controls.Add(card3);

            RefreshState();
        }

        public void RefreshState()
        {
            _layoutToggle.SetCheckedSilent(_service.Config.SaveIconLayouts);
            _contextMenuToggle.SetCheckedSilent(ContextMenuRegistry.IsInstalled());
            _hotkeyBox.Text = _service.Config.Hotkey;
            _defaultPathValue.Text = _service.Config.DefaultDesktopPath;
        }

        private static Panel CreateRoundedCard(int x, int y, int width, int height)
        {
            var panel = new RoundedCardPanel();
            panel.SetBounds(x, y, width, height);
            return panel;
        }

        private static void AddDivider(Panel parent, int y)
        {
            var line = new Panel();
            line.BackColor = ThemePalette.Divider;
            line.SetBounds(14, y, parent.Width - 28, 1);
            parent.Controls.Add(line);
        }

        private static void AddToggleRow(
            Panel card,
            int top,
            string title,
            string subtitle,
            ToggleSwitch toggle,
            Action<bool> onChanged)
        {
            var tLbl = new Label();
            tLbl.Text = title;
            tLbl.Font = ThemePalette.CreateFont(9.5f, FontStyle.Bold);
            tLbl.ForeColor = ThemePalette.TextPrimary;
            tLbl.BackColor = ThemePalette.CardWhite;
            tLbl.SetBounds(14, top + 10, 260, 20);

            var sLbl = new Label();
            sLbl.Text = subtitle;
            sLbl.Font = ThemePalette.CreateFont(8f, FontStyle.Regular);
            sLbl.ForeColor = ThemePalette.TextSecondary;
            sLbl.BackColor = ThemePalette.CardWhite;
            sLbl.SetBounds(14, top + 31, 266, 18);

            toggle.BackColor = ThemePalette.CardWhite;
            toggle.SetBounds(card.Width - 58, top + 16, 44, 24);
            toggle.CheckedChanged += onChanged;

            card.Controls.Add(tLbl);
            card.Controls.Add(sLbl);
            card.Controls.Add(toggle);
        }

        private void OnLayoutToggleChanged(bool enabled)
        {
            _service.Config.SaveIconLayouts = enabled;
            _service.SaveConfig();
            NotifyToast(enabled ? "已开启桌面图标布局记忆" : "已关闭桌面图标布局记忆", false);
        }

        private void OnContextMenuToggleChanged(bool enabled)
        {
            try
            {
                if (enabled)
                {
                    ContextMenuRegistry.Install(Application.ExecutablePath);
                    NotifyToast("已安装右键菜单「设为临时桌面」", false);
                }
                else
                {
                    ContextMenuRegistry.Uninstall();
                    NotifyToast("已卸载文件夹右键菜单", false);
                }
            }
            catch (Exception ex)
            {
                _contextMenuToggle.SetCheckedSilent(ContextMenuRegistry.IsInstalled());
                NotifyToast("右键菜单操作失败: " + ex.Message, true);
            }
        }

        private void OnApplyHotkeyClicked(object sender, EventArgs e)
        {
            string text = (_hotkeyBox.Text ?? string.Empty).Trim();
            uint modifiers;
            Keys key;
            if (!HotkeyWindow.TryParseHotkey(text, out modifiers, out key))
            {
                _hotkeyFeedback.ForeColor = ThemePalette.DangerRed;
                _hotkeyFeedback.Text = "格式无效，请使用如 Ctrl+Alt+D";
                return;
            }

            _service.Config.Hotkey = text;
            _service.SaveConfig();
            if (_onHotkeyChanged != null)
            {
                _onHotkeyChanged();
            }
            _hotkeyFeedback.ForeColor = ThemePalette.AccentBlue;
            _hotkeyFeedback.Text = "已生效: " + text;
            NotifyToast("快捷键已更新为 " + text, false);
        }

        private void NotifyToast(string text, bool isError)
        {
            var handler = _onStatusToast;
            if (handler != null)
            {
                handler(text, isError);
            }
        }

        private sealed class RoundedCardPanel : Panel
        {
            public RoundedCardPanel()
            {
                SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
                BackColor = ThemePalette.CardWhite;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(ThemePalette.Surface);

                RectangleF rect = new RectangleF(0, 0, Width - 1, Height - 1);
                using (var bg = new SolidBrush(ThemePalette.CardWhite))
                using (var border = new Pen(ThemePalette.Border, 1f))
                {
                    ThemePalette.FillRoundedRect(g, bg, rect, 12f);
                    ThemePalette.DrawRoundedRect(g, border, rect, 12f);
                }
            }
        }
    }
}
