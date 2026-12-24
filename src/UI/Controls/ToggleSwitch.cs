using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DesktopFolderSwitcher.UI.Controls
{
    public sealed class ToggleSwitch : Control
    {
        private bool _checked;

        public event Action<bool> CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value)
                {
                    return;
                }
                _checked = value;
                Invalidate();
                var handler = CheckedChanged;
                if (handler != null)
                {
                    handler(_checked);
                }
            }
        }

        public ToggleSwitch()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Size = new Size(44, 24);
            Cursor = Cursors.Hand;
            BackColor = ThemePalette.Surface;
        }

        public void SetCheckedSilent(bool value)
        {
            if (_checked != value)
            {
                _checked = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF track = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
            float radius = track.Height * 0.5f;
            Color trackColor = _checked ? ThemePalette.AccentBlue : ThemePalette.ToggleOff;

            using (var trackBrush = new SolidBrush(trackColor))
            {
                ThemePalette.FillRoundedRect(g, trackBrush, track, radius);
            }

            float pad = 2.5f;
            float knobDiameter = track.Height - pad * 2f;
            float knobX = _checked ? (track.Right - pad - knobDiameter) : (track.Left + pad);
            float knobY = track.Top + pad;

            using (var shadowBrush = new SolidBrush(Color.FromArgb(26, 0, 0, 0)))
            {
                g.FillEllipse(shadowBrush, knobX, knobY + 1f, knobDiameter, knobDiameter);
            }
            using (var knobBrush = new SolidBrush(Color.White))
            {
                g.FillEllipse(knobBrush, knobX, knobY, knobDiameter, knobDiameter);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Checked = !Checked;
            }
        }
    }
}
