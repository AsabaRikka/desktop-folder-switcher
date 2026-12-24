using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace DesktopFolderSwitcher.UI.Controls
{
    public sealed class PopoverHeaderBar : Control
    {
        private Rectangle _gearRect;
        private bool _hoverGear;
        private bool _settingsActive;

        public event Action SettingsClicked;

        public bool SettingsActive
        {
            get { return _settingsActive; }
            set
            {
                if (_settingsActive != value)
                {
                    _settingsActive = value;
                    Invalidate();
                }
            }
        }

        public PopoverHeaderBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = ThemePalette.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float s = g.DpiY / 96f;
            using (var titleFont = ThemePalette.CreateFont(12f, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(ThemePalette.TextPrimary))
            {
                g.DrawString("桌面切换器", titleFont, titleBrush, 16f * s, 14f * s);
            }

            int gearSize = (int)Math.Round(30 * s);
            _gearRect = new Rectangle(Width - (int)Math.Round(44 * s), (int)Math.Round(10 * s), gearSize, gearSize);
            if (_hoverGear || _settingsActive)
            {
                using (var hb = new SolidBrush(ThemePalette.HoverBg))
                {
                    g.FillEllipse(hb, _gearRect);
                }
            }

            ThemePalette.DrawGearIcon(
                g,
                _gearRect.X + _gearRect.Width * 0.5f,
                _gearRect.Y + _gearRect.Height * 0.5f,
                7.5f * s,
                _settingsActive ? ThemePalette.AccentBlue : ThemePalette.TextSecondary);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool over = _gearRect.Contains(e.Location);
            if (over != _hoverGear)
            {
                _hoverGear = over;
                Cursor = over ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverGear)
            {
                _hoverGear = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _gearRect.Contains(e.Location))
            {
                var handler = SettingsClicked;
                if (handler != null) handler();
            }
        }
    }
}
