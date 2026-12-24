using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Models;

namespace DesktopFolderSwitcher.UI
{
    public sealed class QuickSwitchForm : Form
    {
        private sealed class SwitchOption
        {
            public string Title { get; set; }
            public string FolderPath { get; set; }
            public bool IsDefault { get; set; }

            public override string ToString()
            {
                string prefix = IsDefault ? "[默认] " : "";
                return string.Format("{0}{1}  —  {2}", prefix, Title, FolderPath);
            }
        }

        private readonly DesktopSwitcherService _service;
        private readonly Action<string> _onSwitchRequested;
        private readonly Action _onOpenManagerRequested;

        private readonly Label _statusLabel;
        private readonly TextBox _searchBox;
        private readonly ListBox _listBox;
        private readonly List<SwitchOption> _allOptions = new List<SwitchOption>();

        public QuickSwitchForm(
            DesktopSwitcherService service,
            Action<string> onSwitchRequested,
            Action onOpenManagerRequested)
        {
            _service = service;
            _onSwitchRequested = onSwitchRequested;
            _onOpenManagerRequested = onOpenManagerRequested;

            Text = "桌面文件夹切换器 — 快速切换";
            Width = 560;
            Height = 390;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            KeyPreview = true;
            Font = new Font("Microsoft YaHei UI", 9.5f);

            _statusLabel = new Label();
            _statusLabel.Dock = DockStyle.Top;
            _statusLabel.Height = 32;
            _statusLabel.Padding = new Padding(12, 8, 12, 0);
            _statusLabel.AutoEllipsis = true;

            _searchBox = new TextBox();
            _searchBox.Dock = DockStyle.Top;
            _searchBox.Margin = new Padding(12, 6, 12, 6);
            _searchBox.TextChanged += delegate { ApplyFilter(); };
            _searchBox.KeyDown += OnSearchKeyDown;

            var searchPanel = new Panel();
            searchPanel.Dock = DockStyle.Top;
            searchPanel.Height = 36;
            searchPanel.Padding = new Padding(12, 4, 12, 4);
            searchPanel.Controls.Add(_searchBox);

            _listBox = new ListBox();
            _listBox.Dock = DockStyle.Fill;
            _listBox.IntegralHeight = false;
            _listBox.ItemHeight = 24;
            _listBox.DoubleClick += delegate { ConfirmSelection(); };
            _listBox.KeyDown += OnListKeyDown;

            var listPanel = new Panel();
            listPanel.Dock = DockStyle.Fill;
            listPanel.Padding = new Padding(12, 4, 12, 8);
            listPanel.Controls.Add(_listBox);

            var buttonPanel = new FlowLayoutPanel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 46;
            buttonPanel.FlowDirection = FlowDirection.RightToLeft;
            buttonPanel.Padding = new Padding(12, 6, 12, 6);

            var switchBtn = new Button();
            switchBtn.Text = "切换 (Enter)";
            switchBtn.Width = 105;
            switchBtn.Height = 30;
            switchBtn.Click += delegate { ConfirmSelection(); };

            var browseBtn = new Button();
            browseBtn.Text = "临时选文件夹...";
            browseBtn.Width = 120;
            browseBtn.Height = 30;
            browseBtn.Click += OnBrowseClicked;

            var restoreBtn = new Button();
            restoreBtn.Text = "还原默认桌面";
            restoreBtn.Width = 110;
            restoreBtn.Height = 30;
            restoreBtn.Click += delegate
            {
                SwitchAndClose(_service.Config.DefaultDesktopPath);
            };

            var manageBtn = new Button();
            manageBtn.Text = "管理与设置";
            manageBtn.Width = 96;
            manageBtn.Height = 30;
            manageBtn.Click += delegate
            {
                Close();
                if (_onOpenManagerRequested != null)
                {
                    _onOpenManagerRequested();
                }
            };

            buttonPanel.Controls.Add(switchBtn);
            buttonPanel.Controls.Add(browseBtn);
            buttonPanel.Controls.Add(restoreBtn);
            buttonPanel.Controls.Add(manageBtn);

            Controls.Add(listPanel);
            Controls.Add(searchPanel);
            Controls.Add(_statusLabel);
            Controls.Add(buttonPanel);

            KeyDown += OnFormKeyDown;
            Shown += delegate
            {
                RefreshData();
                _searchBox.Focus();
                Activate();
            };
        }

        public void RefreshData()
        {
            string current = _service.GetCurrentDesktopPath();
            bool isDefault = _service.IsUsingDefaultDesktop();
            _statusLabel.Text = string.Format("当前桌面 ({0}): {1}", isDefault ? "默认" : "临时", current);
            _statusLabel.ForeColor = isDefault ? Color.FromArgb(24, 90, 170) : Color.FromArgb(190, 95, 0);

            _allOptions.Clear();
            if (!string.IsNullOrWhiteSpace(_service.Config.DefaultDesktopPath))
            {
                _allOptions.Add(new SwitchOption
                {
                    Title = "默认桌面",
                    FolderPath = _service.Config.DefaultDesktopPath,
                    IsDefault = true
                });
            }

            for (int i = 0; i < _service.Config.Favorites.Count; i++)
            {
                FavoriteFolder fav = _service.Config.Favorites[i];
                if (fav == null || string.IsNullOrWhiteSpace(fav.Path))
                {
                    continue;
                }
                _allOptions.Add(new SwitchOption
                {
                    Title = string.IsNullOrWhiteSpace(fav.Name) ? fav.Path : fav.Name,
                    FolderPath = fav.Path,
                    IsDefault = false
                });
            }

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string keyword = (_searchBox.Text ?? string.Empty).Trim();
            _listBox.BeginUpdate();
            _listBox.Items.Clear();
            for (int i = 0; i < _allOptions.Count; i++)
            {
                var opt = _allOptions[i];
                if (string.IsNullOrEmpty(keyword) ||
                    opt.Title.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    opt.FolderPath.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _listBox.Items.Add(opt);
                }
            }
            if (_listBox.Items.Count > 0)
            {
                _listBox.SelectedIndex = 0;
            }
            _listBox.EndUpdate();
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
            }
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && _listBox.Items.Count > 0)
            {
                int next = Math.Min(_listBox.SelectedIndex + 1, _listBox.Items.Count - 1);
                _listBox.SelectedIndex = next;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && _listBox.Items.Count > 0)
            {
                int prev = Math.Max(_listBox.SelectedIndex - 1, 0);
                _listBox.SelectedIndex = prev;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                ConfirmSelection();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                ConfirmSelection();
                e.Handled = true;
            }
        }

        private void ConfirmSelection()
        {
            var selected = _listBox.SelectedItem as SwitchOption;
            if (selected != null)
            {
                SwitchAndClose(selected.FolderPath);
            }
        }

        private void OnBrowseClicked(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择要临时设为桌面的文件夹";
                dlg.SelectedPath = _service.GetCurrentDesktopPath();
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    SwitchAndClose(dlg.SelectedPath);
                }
            }
        }

        private void SwitchAndClose(string targetPath)
        {
            Close();
            if (_onSwitchRequested != null)
            {
                _onSwitchRequested(targetPath);
            }
        }
    }
}
