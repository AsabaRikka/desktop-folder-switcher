using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.UI.Controls
{
    public sealed class VirtualDesktopPanel : Panel
    {
        private readonly DesktopSwitcherService _service;
        private readonly Func<string, string> _pickFolder;
        private readonly Action<string, bool> _onStatusToast;

        private readonly Label _hintLabel;
        private readonly FolderCardList _list;

        public VirtualDesktopPanel(
            DesktopSwitcherService service,
            Func<string, string> pickFolder,
            Action<string, bool> onStatusToast)
        {
            _service = service;
            _pickFolder = pickFolder;
            _onStatusToast = onStatusToast;

            BackColor = ThemePalette.Surface;

            _hintLabel = new Label();
            _hintLabel.Font = ThemePalette.CreateFont(8.2f, FontStyle.Regular);
            _hintLabel.ForeColor = ThemePalette.TextSecondary;
            _hintLabel.BackColor = ThemePalette.Surface;
            _hintLabel.TextAlign = ContentAlignment.MiddleLeft;

            _list = new FolderCardList();
            _list.ItemActivated += OnDesktopCardClicked;
            _list.ItemRemoveRequested += OnDesktopBindingCleared;

            Controls.Add(_hintLabel);
            Controls.Add(_list);

            ApplyDpiLayout(1f);
        }

        public void ApplyDpiLayout(float s)
        {
            int padX = (int)Math.Round(16 * s);
            int hintH = (int)Math.Round(24 * s);
            _hintLabel.SetBounds(padX, (int)Math.Round(2 * s), Math.Max(100, Width - padX * 2), hintH);
            int listTop = hintH + (int)Math.Round(4 * s);
            _list.SetBounds(0, listTop, Width, Math.Max(60, Height - listTop));
        }

        public void RefreshList()
        {
            bool syncEnabled = _service.Config.EnableVirtualDesktopSync;
            _hintLabel.Text = syncEnabled
                ? "点击绑定文件夹，右键取消绑定（Win+Ctrl+←/→ 自动切换）"
                : "虚拟桌面联动已关闭，可在「设置」页开启";

            var desktops = VirtualDesktopWatcher.GetVirtualDesktops();
            var cards = new List<FolderCardItem>();

            for (int i = 0; i < desktops.Count; i++)
            {
                VirtualDesktopInfo d = desktops[i];
                string bound = _service.GetBoundFolderForVirtualDesktop(d.Id);
                bool hasBinding = !string.IsNullOrEmpty(bound);

                string title = d.IsCurrent ? d.Name + "（当前）" : d.Name;
                string subtitle = hasBinding
                    ? bound + " · 已绑定"
                    : "默认桌面 · 点击绑定文件夹";

                cards.Add(new FolderCardItem
                {
                    Title = title,
                    Subtitle = subtitle,
                    FolderPath = bound,
                    Tag = d.Id,
                    IsActive = d.IsCurrent,
                    CanRemove = hasBinding,
                    RemoveMenuText = "取消绑定（恢复默认桌面）",
                    Kind = hasBinding ? FolderCardKind.Favorite : FolderCardKind.DefaultDesktop
                });
            }

            _list.SetItems(cards);
        }

        private void OnDesktopCardClicked(FolderCardItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Tag) || _pickFolder == null)
            {
                return;
            }

            string selected = _pickFolder("选择要绑定到「" + item.Title + "」的文件夹");
            if (string.IsNullOrWhiteSpace(selected))
            {
                return;
            }

            _service.SetVirtualDesktopBinding(item.Tag, selected);
            if (item.IsActive && _service.Config.EnableVirtualDesktopSync)
            {
                _service.SwitchTo(selected);
            }
            RefreshList();
            NotifyToast("已绑定 " + item.Title + " → " + selected, false);
        }

        private void OnDesktopBindingCleared(FolderCardItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Tag))
            {
                return;
            }

            _service.SetVirtualDesktopBinding(item.Tag, string.Empty);
            if (item.IsActive && _service.Config.EnableVirtualDesktopSync)
            {
                _service.RestoreDefaultDesktop();
            }
            RefreshList();
            NotifyToast("已取消该虚拟桌面绑定", false);
        }

        private void NotifyToast(string text, bool isError)
        {
            var handler = _onStatusToast;
            if (handler != null)
            {
                handler(text, isError);
            }
        }
    }
}
