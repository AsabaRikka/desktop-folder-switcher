using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using DesktopFolderSwitcher.Win32;

namespace DesktopFolderSwitcher.UI.Controls
{
    public sealed class PopoverFooterBar : Control
    {
        private readonly ToggleSwitch _restoreToggle;
        private Rectangle _browseRect;
        private Rectangle _exitRect;
        private int _hoverAction;

        public event Action<bool> RestoreOnExitChanged;
        public event Action BrowseClicked;
        public event Action ExitClicked;

        public PopoverFooterBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = ThemePalette.Surface;

            _restoreToggle = new ToggleSwitch();
            _restoreToggle.CheckedChanged += delegate(bool val)
            {
                var handler = RestoreOnExitChanged;
                if (handler != null)
                {
                    handler(val);
                }
            };
            Controls.Add(_restoreToggle);
            Resize += delegate { PositionToggle(); };
        }

        public void SetRestoreOnExit(bool enabled)
        {
            _restoreToggle.SetCheckedSilent(enabled);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            PositionToggle();
        }

        private void PositionToggle()
        {
            float s = WindowStyleApi.GetDpiScaleForWindow(Handle);
            int w = (int)Math.Round(44 * s);
            int h = (int)Math.Round(24 * s);
            int x = Width - (int)Math.Round(16 * s) - w;
            int y = (int)Math.Round(10 * s);
            _restoreToggle.SetBounds(x, y, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float s = g.DpiY / 96f;

            using (var divPen = new Pen(ThemePalette.Divider, 1f))
            {
                g.DrawLine(divPen, 0, 0, Width, 0);
            }

            using (var rowFont = ThemePalette.CreateFont(9.5f, FontStyle.Regular))
            using (var textBrush = new SolidBrush(ThemePalette.TextPrimary))
            {
                ThemePalette.DrawDesktopGlyph(g, 24f * s, 22f * s, 14f * s, ThemePalette.TextSecondary);
                g.DrawString("退出自动还原", rowFont, textBrush, 42f * s, 13f * s);

                int bottomY = (int)Math.Round(44 * s);
                int btnH = (int)Math.Round(32 * s);
                _browseRect = new Rectangle((int)Math.Round(10 * s), bottomY, (int)Math.Round(168 * s), btnH);
                _exitRect = new Rectangle(Width - (int)Math.Round(90 * s), bottomY, (int)Math.Round(78 * s), btnH);

                if (_hoverAction == 1)
                {
                    using (var hb = new SolidBrush(ThemePalette.HoverBg))
                    {
                        ThemePalette.FillRoundedRect(g, hb, _browseRect, 8f * s);
                    }
                }
                else if (_hoverAction == 2)
                {
                    using (var hb = new SolidBrush(ThemePalette.HoverBg))
                    {
                        ThemePalette.FillRoundedRect(g, hb, _exitRect, 8f * s);
                    }
                }

                ThemePalette.DrawFolderGlyph(g, 24f * s, bottomY + btnH * 0.5f, 14f * s, ThemePalette.TextSecondary);
                g.DrawString("临时选文件夹...", rowFont, textBrush, 42f * s, bottomY + 7f * s);

                ThemePalette.DrawPowerIcon(g, _exitRect.X + 16f * s, bottomY + btnH * 0.5f, 6.5f * s, ThemePalette.TextSecondary);
                g.DrawString("退出", rowFont, textBrush, _exitRect.X + 30f * s, bottomY + 7f * s);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int next = 0;
            if (_browseRect.Contains(e.Location)) next = 1;
            else if (_exitRect.Contains(e.Location)) next = 2;

            if (next != _hoverAction)
            {
                _hoverAction = next;
                Cursor = next > 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverAction != 0)
            {
                _hoverAction = 0;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            if (_browseRect.Contains(e.Location))
            {
                var handler = BrowseClicked;
                if (handler != null) handler();
            }
            else if (_exitRect.Contains(e.Location))
            {
                var handler = ExitClicked;
                if (handler != null) handler();
            }
        }
    }
}
