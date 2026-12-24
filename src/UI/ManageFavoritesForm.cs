using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DesktopFolderSwitcher.Core;
using DesktopFolderSwitcher.Models;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.UI
{
    public sealed class ManageFavoritesForm : Form
    {
        private readonly DesktopSwitcherService _service;
        private readonly Action _onHotkeyChanged;

        private readonly ListView _listView;
        private readonly TextBox _defaultPathBox;
        private readonly TextBox _hotkeyBox;
        private readonly CheckBox _restoreOnExitBox;
        private readonly CheckBox _saveLayoutBox;
        private readonly Label _menuStatusLabel;
        private readonly Button _toggleMenuBtn;

        public ManageFavoritesForm(DesktopSwitcherService service, Action onHotkeyChanged)
        {
            _service = service;
            _onHotkeyChanged = onHotkeyChanged;

            Text = "桌面文件夹切换器 — 管理常用目录与设置";
            Width = 640;
            Height = 470;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9.5f);

            var topGroup = new GroupBox();
            topGroup.Text = "常用目录列表";
            topGroup.SetBounds(12, 10, 600, 220);

            _listView = new ListView();
            _listView.SetBounds(10, 24, 470, 184);
            _listView.View = View.Details;
            _listView.FullRowSelect = true;
            _listView.MultiSelect = false;
            _listView.Columns.Add("名称", 130);
            _listView.Columns.Add("文件夹路径", 330);

            var addBtn = CreateSideButton("添加目录...", 490, 24);
            addBtn.Click += OnAddClicked;
            var removeBtn = CreateSideButton("删除选中", 490, 60);
            removeBtn.Click += OnRemoveClicked;
            var upBtn = CreateSideButton("上移", 490, 96);
            upBtn.Click += delegate { MoveSelected(-1); };
            var downBtn = CreateSideButton("下移", 490, 132);
            downBtn.Click += delegate { MoveSelected(1); };

            topGroup.Controls.Add(_listView);
            topGroup.Controls.Add(addBtn);
            topGroup.Controls.Add(removeBtn);
            topGroup.Controls.Add(upBtn);
            topGroup.Controls.Add(downBtn);

            var settingsGroup = new GroupBox();
            settingsGroup.Text = "通用设置与系统集成";
            settingsGroup.SetBounds(12, 238, 600, 145);

            var defaultLbl = new Label();
            defaultLbl.Text = "默认桌面:";
            defaultLbl.SetBounds(12, 28, 72, 22);

            _defaultPathBox = new TextBox();
            _defaultPathBox.SetBounds(86, 24, 498, 24);
            _defaultPathBox.ReadOnly = true;

            var hotkeyLbl = new Label();
            hotkeyLbl.Text = "快捷键:";
            hotkeyLbl.SetBounds(12, 62, 72, 22);

            _hotkeyBox = new TextBox();
            _hotkeyBox.SetBounds(86, 58, 160, 24);

            _restoreOnExitBox = new CheckBox();
            _restoreOnExitBox.Text = "退出程序时自动还原默认桌面";
            _restoreOnExitBox.SetBounds(270, 59, 300, 24);

            _saveLayoutBox = new CheckBox();
            _saveLayoutBox.Text = "切换时记忆并恢复桌面图标位置";
            _saveLayoutBox.SetBounds(270, 88, 300, 24);

            _menuStatusLabel = new Label();
            _menuStatusLabel.SetBounds(12, 102, 250, 24);

            _toggleMenuBtn = new Button();
            _toggleMenuBtn.SetBounds(270, 114, 190, 24);
            _toggleMenuBtn.Click += OnToggleContextMenuClicked;

            settingsGroup.Controls.Add(defaultLbl);
            settingsGroup.Controls.Add(_defaultPathBox);
            settingsGroup.Controls.Add(hotkeyLbl);
            settingsGroup.Controls.Add(_hotkeyBox);
            settingsGroup.Controls.Add(_restoreOnExitBox);
            settingsGroup.Controls.Add(_saveLayoutBox);
            settingsGroup.Controls.Add(_menuStatusLabel);
            settingsGroup.Controls.Add(_toggleMenuBtn);

            var saveBtn = new Button();
            saveBtn.Text = "保存设置";
            saveBtn.SetBounds(420, 392, 92, 30);
            saveBtn.Click += OnSaveClicked;

            var closeBtn = new Button();
            closeBtn.Text = "关闭";
            closeBtn.SetBounds(520, 392, 92, 30);
            closeBtn.Click += delegate { Close(); };

            Controls.Add(topGroup);
            Controls.Add(settingsGroup);
            Controls.Add(saveBtn);
            Controls.Add(closeBtn);

            LoadValues();
        }

        private static Button CreateSideButton(string text, int x, int y)
        {
            var btn = new Button();
            btn.Text = text;
            btn.SetBounds(x, y, 98, 28);
            return btn;
        }

        private void LoadValues()
        {
            _defaultPathBox.Text = _service.Config.DefaultDesktopPath;
            _hotkeyBox.Text = _service.Config.Hotkey;
            _restoreOnExitBox.Checked = _service.Config.RestoreOnExit;
            _saveLayoutBox.Checked = _service.Config.SaveIconLayouts;
            RefreshFavoritesList();
            RefreshContextMenuStatus();
        }

        private void RefreshFavoritesList()
        {
            _listView.Items.Clear();
            for (int i = 0; i < _service.Config.Favorites.Count; i++)
            {
                FavoriteFolder fav = _service.Config.Favorites[i];
                var item = new ListViewItem(fav.Name);
                item.SubItems.Add(fav.Path);
                _listView.Items.Add(item);
            }
        }

        private void RefreshContextMenuStatus()
        {
            bool installed = ContextMenuRegistry.IsInstalled();
            _menuStatusLabel.Text = installed ? "文件夹右键菜单: 已安装" : "文件夹右键菜单: 未安装";
            _toggleMenuBtn.Text = installed ? "卸载右键菜单" : "安装右键菜单 (设为临时桌面)";
        }

        private void OnAddClicked(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择要加入常用列表的文件夹";
                if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    return;
                }

                string folderPath = dlg.SelectedPath;
                string defaultName = Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar));
                if (string.IsNullOrWhiteSpace(defaultName))
                {
                    defaultName = folderPath;
                }
                _service.AddOrUpdateFavorite(defaultName, folderPath);
                RefreshFavoritesList();
            }
        }

        private void OnRemoveClicked(object sender, EventArgs e)
        {
            if (_listView.SelectedIndices.Count == 0)
            {
                return;
            }
            int idx = _listView.SelectedIndices[0];
            if (idx >= 0 && idx < _service.Config.Favorites.Count)
            {
                _service.Config.Favorites.RemoveAt(idx);
                _service.SaveConfig();
                RefreshFavoritesList();
            }
        }

        private void MoveSelected(int delta)
        {
            if (_listView.SelectedIndices.Count == 0)
            {
                return;
            }
            int idx = _listView.SelectedIndices[0];
            int next = idx + delta;
            if (next < 0 || next >= _service.Config.Favorites.Count)
            {
                return;
            }
            var item = _service.Config.Favorites[idx];
            _service.Config.Favorites.RemoveAt(idx);
            _service.Config.Favorites.Insert(next, item);
            _service.SaveConfig();
            RefreshFavoritesList();
            _listView.Items[next].Selected = true;
        }

        private void OnToggleContextMenuClicked(object sender, EventArgs e)
        {
            try
            {
                if (ContextMenuRegistry.IsInstalled())
                {
                    ContextMenuRegistry.Uninstall();
                    MessageBox.Show(this, "已卸载文件夹右键菜单。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    ContextMenuRegistry.Install(Application.ExecutablePath);
                    MessageBox.Show(this, "已安装右键菜单（无需重启资源管理器，右键文件夹即可使用“设为临时桌面”）。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "操作右键菜单失败: " + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshContextMenuStatus();
        }

        private void OnSaveClicked(object sender, EventArgs e)
        {
            string hotkeyText = (_hotkeyBox.Text ?? string.Empty).Trim();
            uint modifiers;
            Keys key;
            if (!HotkeyWindow.TryParseHotkey(hotkeyText, out modifiers, out key))
            {
                MessageBox.Show(this, "快捷键格式无效，示例: Ctrl+Alt+D", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _service.Config.Hotkey = hotkeyText;
            _service.Config.RestoreOnExit = _restoreOnExitBox.Checked;
            _service.Config.SaveIconLayouts = _saveLayoutBox.Checked;
            _service.SaveConfig();

            if (_onHotkeyChanged != null)
            {
                _onHotkeyChanged();
            }
            MessageBox.Show(this, "设置已保存。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }
}
