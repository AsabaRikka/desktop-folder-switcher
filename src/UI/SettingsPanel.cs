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

        private readonly RoundedCardPanel _card1;
        private readonly RoundedCardPanel _card2;
        private readonly RoundedCardPanel _card3;
        private readonly Panel _divider1;
        private readonly Panel _divider2;
        private readonly Panel _divider3;

        private readonly Label _layoutTitle;
        private readonly Label _layoutSub;
        private readonly ToggleSwitch _layoutToggle;

        private readonly Label _menuTitle;
        private readonly Label _menuSub;
        private readonly ToggleSwitch _contextMenuToggle;

        private readonly Label _vdTitle;
        private readonly Label _vdSub;
        private readonly ToggleSwitch _vdSyncToggle;

        private readonly Label _instantTitle;
        private readonly Label _instantSub;
        private readonly ToggleSwitch _instantToggle;

        private readonly Label _hkTitle;
        private readonly TextBox _hotkeyBox;
        private readonly Button _applyBtn;
        private readonly Label _hotkeyFeedback;

        private readonly Label _defTitle;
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

            _card1 = new RoundedCardPanel();
            _layoutTitle = CreateLabel("记忆图标布局", 9.5f, FontStyle.Bold, ThemePalette.TextPrimary);
            _layoutSub = CreateLabel("切换前后自动保存并恢复坐标", 8f, FontStyle.Regular, ThemePalette.TextSecondary);
            _layoutToggle = new ToggleSwitch();
            _layoutToggle.BackColor = ThemePalette.CardWhite;
            _layoutToggle.CheckedChanged += OnLayoutToggleChanged;

            _divider1 = new Panel();
            _divider1.BackColor = ThemePalette.Divider;

            _menuTitle = CreateLabel("文件夹右键菜单", 9.5f, FontStyle.Bold, ThemePalette.TextPrimary);
            _menuSub = CreateLabel("右键任意文件夹「设为临时桌面」", 8f, FontStyle.Regular, ThemePalette.TextSecondary);
            _contextMenuToggle = new ToggleSwitch();
            _contextMenuToggle.BackColor = ThemePalette.CardWhite;
            _contextMenuToggle.CheckedChanged += OnContextMenuToggleChanged;

            _divider2 = new Panel();
            _divider2.BackColor = ThemePalette.Divider;

            _vdTitle = CreateLabel("虚拟桌面联动", 9.5f, FontStyle.Bold, ThemePalette.TextPrimary);
            _vdSub = CreateLabel("随 Win+Ctrl+←/→ 自动切换绑定目录", 8f, FontStyle.Regular, ThemePalette.TextSecondary);
            _vdSyncToggle = new ToggleSwitch();
            _vdSyncToggle.BackColor = ThemePalette.CardWhite;
            _vdSyncToggle.CheckedChanged += OnVdSyncToggleChanged;

            _divider3 = new Panel();
            _divider3.BackColor = ThemePalette.Divider;

            _instantTitle = CreateLabel("瞬切模式（关闭滑动动画）", 9.5f, FontStyle.Bold, ThemePalette.TextPrimary);
            _instantSub = CreateLabel("关闭系统切换动画，虚拟桌面零滑屏", 8f, FontStyle.Regular, ThemePalette.TextSecondary);
            _instantToggle = new ToggleSwitch();
            _instantToggle.BackColor = ThemePalette.CardWhite;
            _instantToggle.CheckedChanged += OnInstantToggleChanged;

            _card1.Controls.AddRange(new Control[]
            {
                _layoutTitle, _layoutSub, _layoutToggle, _divider1,
                _menuTitle, _menuSub, _contextMenuToggle, _divider2,
                _vdTitle, _vdSub, _vdSyncToggle, _divider3,
                _instantTitle, _instantSub, _instantToggle
            });

            _card2 = new RoundedCardPanel();
            _hkTitle = CreateLabel("全局呼出快捷键", 9.5f, FontStyle.Bold, ThemePalette.TextPrimary);
            _hotkeyBox = new TextBox();
            _hotkeyBox.Font = ThemePalette.CreateFont(9.5f, FontStyle.Regular);
            _hotkeyBox.BorderStyle = BorderStyle.FixedSingle;

            _applyBtn = new Button();
            _applyBtn.Text = "应用";
            _applyBtn.FlatStyle = FlatStyle.Flat;
            _applyBtn.FlatAppearance.BorderSize = 0;
            _applyBtn.BackColor = ThemePalette.AccentBlue;
            _applyBtn.ForeColor = Color.White;
            _applyBtn.Font = ThemePalette.CreateFont(9f, FontStyle.Bold);
            _applyBtn.Cursor = Cursors.Hand;
            _applyBtn.Click += OnApplyHotkeyClicked;

            _hotkeyFeedback = CreateLabel("示例: Ctrl+Alt+D / Ctrl+Shift+D", 8f, FontStyle.Regular, ThemePalette.TextSecondary);
            _card2.Controls.AddRange(new Control[] { _hkTitle, _hotkeyBox, _applyBtn, _hotkeyFeedback });

            _card3 = new RoundedCardPanel();
            _defTitle = CreateLabel("已锁定的默认桌面", 9.5f, FontStyle.Bold, ThemePalette.TextPrimary);
            _defaultPathValue = CreateLabel(string.Empty, 8.5f, FontStyle.Regular, ThemePalette.TextSecondary);
            _defaultPathValue.AutoEllipsis = true;
            _card3.Controls.AddRange(new Control[] { _defTitle, _defaultPathValue });

            Controls.Add(_card1);
            Controls.Add(_card2);
            Controls.Add(_card3);

            ApplyDpiLayout(1f);
            RefreshState();
        }

        public void ApplyDpiLayout(float s)
        {
            int padX = S(14, s);
            int scrollReserve = S(16, s);
            int cardW = Math.Max(S(334, s), Width - padX * 2 - scrollReserve);
            int innerPad = S(14, s);
            int toggleW = S(44, s);
            int toggleH = S(24, s);
            int textW = cardW - innerPad * 2 - toggleW - S(8, s);

            _card1.SetBounds(padX, S(4, s), cardW, S(232, s));
            _layoutTitle.SetBounds(innerPad, S(10, s), textW, S(20, s));
            _layoutSub.SetBounds(innerPad, S(31, s), textW, S(18, s));
            _layoutToggle.SetBounds(cardW - innerPad - toggleW, S(17, s), toggleW, toggleH);

            _divider1.SetBounds(innerPad, S(58, s), cardW - innerPad * 2, 1);

            _menuTitle.SetBounds(innerPad, S(68, s), textW, S(20, s));
            _menuSub.SetBounds(innerPad, S(89, s), textW, S(18, s));
            _contextMenuToggle.SetBounds(cardW - innerPad - toggleW, S(75, s), toggleW, toggleH);

            _divider2.SetBounds(innerPad, S(116, s), cardW - innerPad * 2, 1);

            _vdTitle.SetBounds(innerPad, S(126, s), textW, S(20, s));
            _vdSub.SetBounds(innerPad, S(147, s), textW, S(18, s));
            _vdSyncToggle.SetBounds(cardW - innerPad - toggleW, S(133, s), toggleW, toggleH);

            _divider3.SetBounds(innerPad, S(174, s), cardW - innerPad * 2, 1);

            _instantTitle.SetBounds(innerPad, S(184, s), textW, S(20, s));
            _instantSub.SetBounds(innerPad, S(205, s), textW, S(18, s));
            _instantToggle.SetBounds(cardW - innerPad - toggleW, S(191, s), toggleW, toggleH);

            _card2.SetBounds(padX, S(246, s), cardW, S(100, s));
            _hkTitle.SetBounds(innerPad, S(12, s), cardW - innerPad * 2, S(22, s));
            int btnW = S(84, s);
            int boxW = cardW - innerPad * 2 - btnW - S(10, s);
            _hotkeyBox.SetBounds(innerPad, S(40, s), boxW, S(26, s));
            _applyBtn.SetBounds(innerPad + boxW + S(10, s), S(39, s), btnW, S(28, s));
            _hotkeyFeedback.SetBounds(innerPad, S(74, s), cardW - innerPad * 2, S(18, s));

            _card3.SetBounds(padX, S(356, s), cardW, S(74, s));
            _defTitle.SetBounds(innerPad, S(12, s), cardW - innerPad * 2, S(22, s));
            _defaultPathValue.SetBounds(innerPad, S(38, s), cardW - innerPad * 2, S(22, s));
        }

        public void RefreshState()
        {
            _layoutToggle.SetCheckedSilent(_service.Config.SaveIconLayouts);
            _contextMenuToggle.SetCheckedSilent(ContextMenuRegistry.IsInstalled());
            _vdSyncToggle.SetCheckedSilent(_service.Config.EnableVirtualDesktopSync);
            _instantToggle.SetCheckedSilent(!WindowStyleApi.GetClientAreaAnimation());
            _hotkeyBox.Text = _service.Config.Hotkey;
            _defaultPathValue.Text = _service.Config.DefaultDesktopPath;
        }

        private static int S(int px, float scale)
        {
            return (int)Math.Round(px * scale);
        }

        private static Label CreateLabel(string text, float pt, FontStyle style, Color color)
        {
            var lbl = new Label();
            lbl.Text = text;
            lbl.Font = ThemePalette.CreateFont(pt, style);
            lbl.ForeColor = color;
            lbl.BackColor = ThemePalette.CardWhite;
            return lbl;
        }

        private void OnLayoutToggleChanged(bool enabled)
        {
            _service.Config.SaveIconLayouts = enabled;
            _service.SaveConfig();
            NotifyToast(enabled ? "已开启桌面图标布局记忆" : "已关闭桌面图标布局记忆", false);
        }

        private void OnVdSyncToggleChanged(bool enabled)
        {
            _service.Config.EnableVirtualDesktopSync = enabled;
            _service.SaveConfig();
            NotifyToast(enabled ? "已开启虚拟桌面自动联动" : "已关闭虚拟桌面自动联动", false);
        }

        private void OnInstantToggleChanged(bool instantEnabled)
        {
            bool ok = WindowStyleApi.SetClientAreaAnimation(!instantEnabled);
            if (!ok)
            {
                _instantToggle.SetCheckedSilent(!WindowStyleApi.GetClientAreaAnimation());
                NotifyToast("修改系统动画设置失败", true);
                return;
            }
            NotifyToast(instantEnabled ? "已开启瞬切模式（关闭系统滑动动画）" : "已恢复 Windows 系统动画", false);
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

                float radius = 12f * (g.DpiY / 96f);
                RectangleF rect = new RectangleF(0, 0, Width - 1, Height - 1);
                using (var bg = new SolidBrush(ThemePalette.CardWhite))
                using (var border = new Pen(ThemePalette.Border, 1f))
                {
                    ThemePalette.FillRoundedRect(g, bg, rect, radius);
                    ThemePalette.DrawRoundedRect(g, border, rect, radius);
                }
            }
        }
    }
}
