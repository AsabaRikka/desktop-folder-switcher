using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace DesktopFolderSwitcher.UI.Controls
{
    public enum FolderCardKind
    {
        DefaultDesktop,
        ActiveTemporary,
        Favorite,
        AddAction
    }

    public sealed class FolderCardItem
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string FolderPath { get; set; }
        public string Tag { get; set; }
        public bool IsActive { get; set; }
        public bool CanRemove { get; set; }
        public string RemoveMenuText { get; set; }
        public FolderCardKind Kind { get; set; }
    }

    public sealed class FolderCardList : Control
    {
        private readonly List<FolderCardItem> _items = new List<FolderCardItem>();
        private readonly Font _titleFont;
        private readonly Font _subFont;

        private int _hoverIndex = -1;
        private int _focusedIndex = 0;
        private int _scrollOffset = 0;
        private int _rowHeight = 64;
        private int _rowGap = 4;

        public event Action<FolderCardItem> ItemActivated;
        public event Action<FolderCardItem> ItemRemoveRequested;

        public FolderCardList()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);
            BackColor = ThemePalette.Surface;
            Cursor = Cursors.Hand;
            _titleFont = ThemePalette.CreateFont(10f, FontStyle.Bold);
            _subFont = ThemePalette.CreateFont(8.5f, FontStyle.Regular);
        }

        public void SetItems(IList<FolderCardItem> items)
        {
            _items.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    _items.Add(items[i]);
                }
            }
            _hoverIndex = -1;
            _focusedIndex = _items.Count > 0 ? 0 : -1;
            ClampScroll();
            Invalidate();
        }

        public void MoveFocus(int delta)
        {
            if (_items.Count == 0)
            {
                return;
            }
            int next = _focusedIndex + delta;
            if (next < 0) next = 0;
            if (next >= _items.Count) next = _items.Count - 1;
            _focusedIndex = next;
            EnsureVisible(_focusedIndex);
            Invalidate();
        }

        public void ActivateFocused()
        {
            if (_focusedIndex >= 0 && _focusedIndex < _items.Count)
            {
                RaiseActivated(_items[_focusedIndex]);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float scale = g.DpiY / 96f;
            _rowHeight = (int)Math.Round(64 * scale);
            _rowGap = (int)Math.Round(4 * scale);
            int padX = (int)Math.Round(10 * scale);
            int radius = (int)Math.Round(12 * scale);

            for (int i = 0; i < _items.Count; i++)
            {
                int y = i * (_rowHeight + _rowGap) - _scrollOffset;
                if (y + _rowHeight < 0 || y > Height)
                {
                    continue;
                }

                FolderCardItem item = _items[i];
                RectangleF cardRect = new RectangleF(padX, y, Width - padX * 2, _rowHeight);

                bool isHovered = i == _hoverIndex;
                bool isFocused = i == _focusedIndex && _hoverIndex == -1;

                if (item.IsActive)
                {
                    using (var bg = new SolidBrush(ThemePalette.SelectedBg))
                    {
                        ThemePalette.FillRoundedRect(g, bg, cardRect, radius);
                    }
                }
                else if (isHovered || isFocused)
                {
                    using (var bg = new SolidBrush(ThemePalette.HoverBg))
                    {
                        ThemePalette.FillRoundedRect(g, bg, cardRect, radius);
                    }
                }

                DrawBadge(g, cardRect, item, scale);
                DrawTextBlock(g, cardRect, item, scale);
                DrawTrailingIcon(g, cardRect, item, scale);
            }
        }

        private void DrawBadge(Graphics g, RectangleF cardRect, FolderCardItem item, float scale)
        {
            float size = 38f * scale;
            float x = cardRect.X + 12f * scale;
            float y = cardRect.Y + (cardRect.Height - size) * 0.5f;
            Color bgColor = ThemePalette.BadgeNeutral;
            Color glyphColor = ThemePalette.TextPrimary;

            if (item.Kind == FolderCardKind.DefaultDesktop)
            {
                bgColor = item.IsActive ? ThemePalette.BadgeBlue : ThemePalette.BadgeNeutral;
                glyphColor = item.IsActive ? ThemePalette.AccentBlue : ThemePalette.TextPrimary;
            }
            else if (item.Kind == FolderCardKind.ActiveTemporary)
            {
                bgColor = ThemePalette.BadgeAmber;
                glyphColor = ThemePalette.AccentAmber;
            }
            else if (item.Kind == FolderCardKind.Favorite)
            {
                bgColor = item.IsActive ? ThemePalette.BadgeBlue : ThemePalette.BadgeNeutral;
                glyphColor = item.IsActive ? ThemePalette.AccentBlue : Color.FromArgb(75, 85, 99);
            }
            else if (item.Kind == FolderCardKind.AddAction)
            {
                bgColor = ThemePalette.BadgeNeutral;
                glyphColor = ThemePalette.TextSecondary;
            }

            using (var brush = new SolidBrush(bgColor))
            {
                g.FillEllipse(brush, x, y, size, size);
            }

            float cx = x + size * 0.5f;
            float cy = y + size * 0.5f;
            if (item.Kind == FolderCardKind.DefaultDesktop)
            {
                ThemePalette.DrawDesktopGlyph(g, cx, cy, 16f * scale, glyphColor);
            }
            else if (item.Kind == FolderCardKind.AddAction)
            {
                ThemePalette.DrawPlusIcon(g, cx, cy, 13f * scale, glyphColor);
            }
            else
            {
                ThemePalette.DrawFolderGlyph(g, cx, cy, 16f * scale, glyphColor);
            }
        }

        private void DrawTextBlock(Graphics g, RectangleF cardRect, FolderCardItem item, float scale)
        {
            float left = cardRect.X + 62f * scale;
            float rightPad = 36f * scale;
            float textWidth = Math.Max(40f, cardRect.Right - left - rightPad);

            Color titleColor = item.IsActive ? ThemePalette.AccentBlue : ThemePalette.TextPrimary;
            Color subColor = item.IsActive ? Color.FromArgb(71, 105, 165) : ThemePalette.TextSecondary;

            RectangleF titleRect = new RectangleF(left, cardRect.Y + 11f * scale, textWidth, 22f * scale);
            RectangleF subRect = new RectangleF(left, cardRect.Y + 34f * scale, textWidth, 18f * scale);

            using (var titleBrush = new SolidBrush(titleColor))
            using (var subBrush = new SolidBrush(subColor))
            using (var sf = new StringFormat())
            {
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.LineAlignment = StringAlignment.Center;

                g.DrawString(item.Title ?? string.Empty, _titleFont, titleBrush, titleRect, sf);
                g.DrawString(item.Subtitle ?? string.Empty, _subFont, subBrush, subRect, sf);
            }
        }

        private void DrawTrailingIcon(Graphics g, RectangleF cardRect, FolderCardItem item, float scale)
        {
            float cx = cardRect.Right - 20f * scale;
            float cy = cardRect.Y + cardRect.Height * 0.5f;

            if (item.Kind == FolderCardKind.AddAction)
            {
                ThemePalette.DrawPlusIcon(g, cx, cy, 11f * scale, ThemePalette.TextSecondary);
            }
            else if (item.IsActive)
            {
                ThemePalette.DrawCheckMark(g, cx, cy, 12f * scale, ThemePalette.AccentBlue);
            }
            else
            {
                ThemePalette.DrawChevronRight(g, cx, cy, 10f * scale, ThemePalette.TextSecondary);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTestRow(e.Y);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                if (idx >= 0)
                {
                    _focusedIndex = idx;
                }
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int idx = HitTestRow(e.Y);
            if (idx < 0 || idx >= _items.Count)
            {
                return;
            }
            _focusedIndex = idx;
            Invalidate();

            FolderCardItem item = _items[idx];
            if (e.Button == MouseButtons.Left)
            {
                RaiseActivated(item);
            }
            else if (e.Button == MouseButtons.Right && (item.Kind == FolderCardKind.Favorite || item.CanRemove))
            {
                var menu = new ContextMenuStrip();
                string label = string.IsNullOrWhiteSpace(item.RemoveMenuText) ? "从常用列表移除" : item.RemoveMenuText;
                var remove = new ToolStripMenuItem(label);
                remove.Click += delegate
                {
                    var handler = ItemRemoveRequested;
                    if (handler != null)
                    {
                        handler(item);
                    }
                };
                menu.Items.Add(remove);
                menu.Show(this, e.Location);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scrollOffset -= e.Delta / 2;
            ClampScroll();
            Invalidate();
        }

        private int HitTestRow(int y)
        {
            int stride = _rowHeight + _rowGap;
            if (stride <= 0)
            {
                return -1;
            }
            int idx = (y + _scrollOffset) / stride;
            if (idx < 0 || idx >= _items.Count)
            {
                return -1;
            }
            int rowTop = idx * stride - _scrollOffset;
            if (y < rowTop || y > rowTop + _rowHeight)
            {
                return -1;
            }
            return idx;
        }

        private void EnsureVisible(int index)
        {
            int stride = _rowHeight + _rowGap;
            int top = index * stride;
            int bottom = top + _rowHeight;
            if (top < _scrollOffset)
            {
                _scrollOffset = top;
            }
            else if (bottom > _scrollOffset + Height)
            {
                _scrollOffset = bottom - Height;
            }
            ClampScroll();
        }

        private void ClampScroll()
        {
            int contentHeight = _items.Count * (_rowHeight + _rowGap);
            int maxScroll = Math.Max(0, contentHeight - Height);
            if (_scrollOffset < 0) _scrollOffset = 0;
            if (_scrollOffset > maxScroll) _scrollOffset = maxScroll;
        }

        private void RaiseActivated(FolderCardItem item)
        {
            var handler = ItemActivated;
            if (handler != null && item != null)
            {
                handler(item);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
