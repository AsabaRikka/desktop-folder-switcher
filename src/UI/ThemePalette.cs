using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DesktopFolderSwitcher.UI
{
    public static class ThemePalette
    {
        public static readonly Color Surface = Color.FromArgb(245, 246, 248);
        public static readonly Color CardWhite = Color.FromArgb(255, 255, 255);
        public static readonly Color SegmentTrack = Color.FromArgb(230, 232, 236);
        public static readonly Color HoverBg = Color.FromArgb(233, 236, 240);
        public static readonly Color SelectedBg = Color.FromArgb(220, 233, 252);
        public static readonly Color BadgeNeutral = Color.FromArgb(234, 236, 240);
        public static readonly Color BadgeBlue = Color.FromArgb(212, 227, 252);
        public static readonly Color BadgeAmber = Color.FromArgb(254, 236, 210);
        public static readonly Color Border = Color.FromArgb(225, 228, 234);
        public static readonly Color Divider = Color.FromArgb(228, 231, 236);

        public static readonly Color TextPrimary = Color.FromArgb(24, 24, 27);
        public static readonly Color TextSecondary = Color.FromArgb(113, 113, 122);
        public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentAmber = Color.FromArgb(217, 119, 6);
        public static readonly Color DangerRed = Color.FromArgb(220, 38, 38);
        public static readonly Color ToggleOff = Color.FromArgb(203, 208, 216);

        public static Font CreateFont(float sizePt, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", sizePt, style, GraphicsUnit.Point);
        }

        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            if (d <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundedRect(Graphics g, Brush brush, RectangleF rect, float radius)
        {
            using (var path = CreateRoundedRect(rect, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRoundedRect(Graphics g, Pen pen, RectangleF rect, float radius)
        {
            using (var path = CreateRoundedRect(rect, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        public static void DrawChevronRight(Graphics g, float cx, float cy, float size, Color color)
        {
            using (var pen = new Pen(color, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                float half = size * 0.5f;
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - half * 0.5f, cy - half),
                    new PointF(cx + half * 0.5f, cy),
                    new PointF(cx - half * 0.5f, cy + half)
                });
            }
        }

        public static void DrawCheckMark(Graphics g, float cx, float cy, float size, Color color)
        {
            using (var pen = new Pen(color, 2.0f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - size * 0.45f, cy + size * 0.02f),
                    new PointF(cx - size * 0.12f, cy + size * 0.38f),
                    new PointF(cx + size * 0.48f, cy - size * 0.36f)
                });
            }
        }

        public static void DrawPlusIcon(Graphics g, float cx, float cy, float size, Color color)
        {
            using (var pen = new Pen(color, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float half = size * 0.5f;
                g.DrawLine(pen, cx - half, cy, cx + half, cy);
                g.DrawLine(pen, cx, cy - half, cx, cy + half);
            }
        }

        public static void DrawGearIcon(Graphics g, float cx, float cy, float radius, Color color)
        {
            using (var pen = new Pen(color, 1.6f))
            {
                g.DrawEllipse(pen, cx - radius * 0.42f, cy - radius * 0.42f, radius * 0.84f, radius * 0.84f);
                g.DrawEllipse(pen, cx - radius * 0.78f, cy - radius * 0.78f, radius * 1.56f, radius * 1.56f);
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float x1 = cx + (float)(Math.Cos(angle) * radius * 0.78);
                    float y1 = cy + (float)(Math.Sin(angle) * radius * 0.78);
                    float x2 = cx + (float)(Math.Cos(angle) * radius * 1.05);
                    float y2 = cy + (float)(Math.Sin(angle) * radius * 1.05);
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
            }
        }

        public static void DrawPowerIcon(Graphics g, float cx, float cy, float radius, Color color)
        {
            using (var pen = new Pen(color, 1.7f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                var rect = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);
                g.DrawArc(pen, rect, -50f, 280f);
                g.DrawLine(pen, cx, cy - radius * 1.15f, cx, cy - radius * 0.1f);
            }
        }

        public static void DrawDesktopGlyph(Graphics g, float cx, float cy, float size, Color color)
        {
            using (var pen = new Pen(color, 1.7f))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float w = size;
                float h = size * 0.68f;
                var screen = new RectangleF(cx - w * 0.5f, cy - h * 0.62f, w, h);
                DrawRoundedRect(g, pen, screen, 2.5f);
                g.DrawLine(pen, cx, screen.Bottom, cx, screen.Bottom + size * 0.22f);
                g.DrawLine(pen, cx - size * 0.28f, screen.Bottom + size * 0.22f, cx + size * 0.28f, screen.Bottom + size * 0.22f);
            }
        }

        public static void DrawFolderGlyph(Graphics g, float cx, float cy, float size, Color color)
        {
            using (var pen = new Pen(color, 1.7f))
            {
                pen.LineJoin = LineJoin.Round;
                float w = size;
                float h = size * 0.74f;
                float left = cx - w * 0.5f;
                float top = cy - h * 0.5f;
                var pts = new[]
                {
                    new PointF(left, top + 2.5f),
                    new PointF(left + w * 0.36f, top + 2.5f),
                    new PointF(left + w * 0.46f, top + h * 0.24f),
                    new PointF(left + w, top + h * 0.24f),
                    new PointF(left + w, top + h),
                    new PointF(left, top + h),
                    new PointF(left, top + 2.5f)
                };
                g.DrawLines(pen, pts);
            }
        }
    }
}
