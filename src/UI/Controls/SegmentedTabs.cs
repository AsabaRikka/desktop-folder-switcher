using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace DesktopFolderSwitcher.UI.Controls
{
    public sealed class SegmentedTabs : Control
    {
        private string[] _tabs = new[] { "目录", "设置" };
        private int _selectedIndex;
        private int _hoverIndex = -1;

        public event Action<int> SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < 0 || value >= _tabs.Length || value == _selectedIndex)
                {
                    return;
                }
                _selectedIndex = value;
                Invalidate();
                var handler = SelectedIndexChanged;
                if (handler != null)
                {
                    handler(_selectedIndex);
                }
            }
        }

        public SegmentedTabs(params string[] tabs)
        {
            if (tabs != null && tabs.Length > 0)
            {
                _tabs = tabs;
            }
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Cursor = Cursors.Hand;
            Font = ThemePalette.CreateFont(9.5f, FontStyle.Regular);
            BackColor = ThemePalette.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF trackRect = new RectangleF(0, 0, Width - 1, Height - 1);
            float radius = trackRect.Height * 0.5f;
            using (var trackBrush = new SolidBrush(ThemePalette.SegmentTrack))
            {
                ThemePalette.FillRoundedRect(g, trackBrush, trackRect, radius);
            }

            int count = _tabs.Length;
            float pad = 3f;
            float segWidth = (trackRect.Width - pad * 2f) / count;
            float segHeight = trackRect.Height - pad * 2f;

            for (int i = 0; i < count; i++)
            {
                RectangleF segRect = new RectangleF(pad + i * segWidth, pad, segWidth, segHeight);
                bool isSelected = i == _selectedIndex;
                bool isHover = i == _hoverIndex && !isSelected;

                if (isSelected)
                {
                    using (var pillBrush = new SolidBrush(ThemePalette.CardWhite))
                    {
                        ThemePalette.FillRoundedRect(g, pillBrush, segRect, segHeight * 0.5f);
                    }
                }
                else if (isHover)
                {
                    using (var hoverBrush = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                    {
                        ThemePalette.FillRoundedRect(g, hoverBrush, segRect, segHeight * 0.5f);
                    }
                }

                Color textColor = isSelected ? ThemePalette.TextPrimary : ThemePalette.TextSecondary;
                using (var textBrush = new SolidBrush(textColor))
                using (var sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(_tabs[i], Font, textBrush, segRect, sf);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTest(e.X);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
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
            if (e.Button == MouseButtons.Left)
            {
                int idx = HitTest(e.X);
                if (idx >= 0)
                {
                    SelectedIndex = idx;
                }
            }
        }

        private int HitTest(int x)
        {
            if (Width <= 0 || _tabs.Length == 0)
            {
                return -1;
            }
            int idx = (int)(x / (Width / (float)_tabs.Length));
            if (idx < 0) idx = 0;
            if (idx >= _tabs.Length) idx = _tabs.Length - 1;
            return idx;
        }
    }
}
