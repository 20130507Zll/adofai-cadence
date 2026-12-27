using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AdofaiAutoPlayer
{
    internal static class Palette
    {
        public static readonly Color Bg = Color.FromArgb(9, 12, 23);
        public static readonly Color Sidebar = Color.FromArgb(12, 17, 31);
        public static readonly Color SidebarLine = Color.FromArgb(25, 34, 55);
        public static readonly Color Card = Color.FromArgb(18, 25, 43);
        public static readonly Color CardAlt = Color.FromArgb(22, 31, 52);
        public static readonly Color CardHover = Color.FromArgb(28, 40, 67);
        public static readonly Color Field = Color.FromArgb(17, 26, 43);
        public static readonly Color Border = Color.FromArgb(38, 51, 78);
        public static readonly Color BorderSoft = Color.FromArgb(29, 40, 63);
        public static readonly Color Text = Color.FromArgb(239, 245, 255);
        public static readonly Color Muted = Color.FromArgb(139, 157, 185);
        public static readonly Color Dim = Color.FromArgb(94, 111, 139);
        public static readonly Color Cyan = Color.FromArgb(69, 226, 224);
        public static readonly Color Pink = Color.FromArgb(255, 103, 159);
        public static readonly Color Purple = Color.FromArgb(143, 120, 255);
        public static readonly Color Amber = Color.FromArgb(255, 195, 112);
        public static readonly Color Green = Color.FromArgb(91, 225, 165);
        public static readonly Color Red = Color.FromArgb(255, 115, 131);
        public static readonly Color RedDark = Color.FromArgb(71, 36, 48);
        public static readonly Color RedText = Color.FromArgb(255, 193, 199);
    }

    internal static class Draw
    {
        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0.01f) { p.AddRectangle(r); return p; }
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Alpha(Color c, int a)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B);
        }
    }

    /// <summary>A softly rounded card with a flat fill or diagonal gradient.</summary>
    internal sealed class RoundedPanel : Panel
    {
        public int Radius = 18;
        public Color FillColor = Palette.Card;
        public Color FillColor2 = Color.Empty;
        public Color BorderColor = Palette.BorderSoft;
        public float BorderWidth = 1f;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, ClientSize.Width - 1.0f, ClientSize.Height - 1.0f);
            using (GraphicsPath path = Draw.Round(r, Radius))
            {
                if (FillColor2.IsEmpty)
                {
                    using (SolidBrush b = new SolidBrush(FillColor)) g.FillPath(b, path);
                }
                else
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(
                        new RectangleF(0, 0, Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height)),
                        FillColor, FillColor2, 32f)) g.FillPath(b, path);
                }
                if (BorderWidth > 0f)
                {
                    using (Pen p = new Pen(BorderColor, BorderWidth)) g.DrawPath(p, path);
                }
            }
        }
    }

    /// <summary>Rounded, hover-aware button drawn in the app palette.</summary>
    internal sealed class ModernButton : Control
    {
        public Color NormalColor = Palette.CardAlt;
        public Color HoverColor = Palette.CardHover;
        public Color PressedColor = Color.FromArgb(22, 35, 58);
        public Color TextColor = Palette.Text;
        public Color OutlineColor = Color.Empty;
        public int Radius = 11;
        public bool Bold = true;
        public float FontSize = 10f;
        public ContentAlignment Align = ContentAlignment.MiddleCenter;
        private bool hover, pressed;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Height = 44;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color behind = Palette.Bg;
            if (Parent != null)
            {
                RoundedPanel rp = Parent as RoundedPanel;
                behind = rp != null ? rp.FillColor : Parent.BackColor;
            }
            g.Clear(behind);
            RectangleF r = new RectangleF(0.5f, 0.5f, ClientSize.Width - 1.0f, ClientSize.Height - 1.0f);
            Color fill = pressed ? PressedColor : (hover ? HoverColor : NormalColor);
            if (!Enabled) fill = Color.FromArgb(25, 34, 51);
            using (GraphicsPath path = Draw.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (!OutlineColor.IsEmpty)
                {
                    using (Pen p = new Pen(Enabled ? OutlineColor : Palette.Border, 1.2f)) g.DrawPath(p, path);
                }
                if (Focused && Enabled)
                {
                    using (Pen p = new Pen(Draw.Alpha(Palette.Cyan, 165), 1.5f))
                    {
                        p.DashStyle = DashStyle.Dot;
                        g.DrawPath(p, path);
                    }
                }
            }
            Color tc = Enabled ? TextColor : Palette.Dim;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (Align == ContentAlignment.MiddleLeft) flags |= TextFormatFlags.Left | TextFormatFlags.LeftAndRightPadding;
            else flags |= TextFormatFlags.HorizontalCenter;
            Rectangle tr = ClientRectangle;
            tr.X += 16; tr.Width -= 32;
            using (Font f = new Font("Microsoft YaHei UI", FontSize, Bold ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Text, f, tr, tc, flags);
        }
    }

    /// <summary>A compact sidebar navigation item.</summary>
    internal sealed class NavButton : Control
    {
        public bool Selected;
        public string Glyph = "";
        private bool hover;
        public Color Accent = Palette.Cyan;

        public NavButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Palette.Sidebar;
            Cursor = Cursors.Hand;
            Height = 46;
            TabStop = true;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            if (Selected)
            {
                using (GraphicsPath path = Draw.Round(r, 11))
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new RectangleF(0, 0, ClientSize.Width, ClientSize.Height),
                    Color.FromArgb(28, 49, 72), Color.FromArgb(26, 34, 61), 0f))
                    g.FillPath(b, path);
                using (SolidBrush b = new SolidBrush(Accent)) g.FillRectangle(b, 0, 13, 3, ClientSize.Height - 26);
            }
            else if (hover)
            {
                using (GraphicsPath path = Draw.Round(r, 11))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(21, 30, 50))) g.FillPath(b, path);
            }
            Color tc = Selected ? Palette.Text : Palette.Muted;
            using (Font f = new Font("Microsoft YaHei UI", 10f, Selected ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Selected ? Accent : Palette.Dim))
            {
                if (Glyph.Length > 0)
                    g.DrawString(Glyph, new Font("Segoe UI Symbol", 11f), b, new PointF(15, (Height - 21) / 2f));
                b.Color = tc;
                g.DrawString(Text, f, b, new PointF(Glyph.Length > 0 ? 47f : 18f, (Height - 20) / 2f));
            }
            if (Focused)
                using (Pen p = new Pen(Draw.Alpha(Palette.Cyan, 130), 1f))
                    using (GraphicsPath path = Draw.Round(r, 11)) g.DrawPath(p, path);
        }
    }

    internal sealed class StatusPill : Control
    {
        public Color DotColor = Palette.Amber;
        public Color FillColor = Color.FromArgb(34, 37, 55);
        public Color TextColor = Palette.Amber;
        public StatusPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Card;
            Height = 32;
            Width = 250;
        }
        public void Set(string text, Color dot, Color textColor, Color fill)
        {
            Text = text; DotColor = dot; TextColor = textColor; FillColor = fill; Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (GraphicsPath path = Draw.Round(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f))
            using (SolidBrush b = new SolidBrush(FillColor)) g.FillPath(b, path);
            float cy = Height / 2f;
            using (SolidBrush b = new SolidBrush(DotColor)) g.FillEllipse(b, 12, cy - 4.5f, 9, 9);
            using (Font f = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, Text, f, new Rectangle(29, 0, Width - 36, Height), TextColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class GradientProgress : Control
    {
        private int val;
        public int Value { get { return val; } set { val = Math.Max(0, Math.Min(1000, value)); Invalidate(); } }
        public GradientProgress()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Card;
            Height = 12;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF track = new RectangleF(0, 1, ClientSize.Width, Math.Max(4, ClientSize.Height - 2));
            using (GraphicsPath p = Draw.Round(track, track.Height / 2f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(39, 52, 79))) g.FillPath(b, p);
            if (val > 0)
            {
                float w = Math.Max(Math.Min(ClientSize.Height, ClientSize.Width), ClientSize.Width * val / 1000f);
                w = Math.Min(w, ClientSize.Width);
                RectangleF fill = new RectangleF(0, 1, w, track.Height);
                using (GraphicsPath p = Draw.Round(fill, track.Height / 2f))
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new RectangleF(0, 0, Math.Max(2, ClientSize.Width), Math.Max(2, ClientSize.Height)),
                    Palette.Cyan, Palette.Pink, 0f)) g.FillPath(b, p);
            }
        }
    }

    /// <summary>Small on/off switch with a sliding pill.</summary>
    internal sealed class Switch : Control
    {
        private bool on;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); } }
        }
        public Switch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Palette.Card;
            Size = new Size(48, 26);
            Cursor = Cursors.Hand;
            TabStop = true;
        }
        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            on = !on; Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(1, 2, Width - 3, Height - 4);
            using (GraphicsPath path = Draw.Round(r, r.Height / 2f))
            using (SolidBrush b = new SolidBrush(!Enabled ? Color.FromArgb(37, 47, 68) : (on ? Palette.Cyan : Color.FromArgb(48, 62, 88)))) g.FillPath(b, path);
            float d = r.Height - 6;
            float x = on ? r.Right - d - 3 : r.X + 3;
            using (SolidBrush b = new SolidBrush(on ? Palette.Bg : Palette.Text)) g.FillEllipse(b, x, r.Y + 3, d, d);
            if (Focused) using (Pen p = new Pen(Color.FromArgb(160, Palette.Cyan), 1f)) g.DrawEllipse(p, -1, -1, Width, Height);
        }
    }

    /// <summary>Brand glyph: a rounded gradient tile with two orbiting planets.</summary>
    internal sealed class BrandGlyph : Control
    {
        public BrandGlyph()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Palette.Sidebar;
            Size = new Size(52, 52);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Draw.Round(r, 14))
            using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(255, 92, 141), Color.FromArgb(102, 86, 255), 42f)) g.FillPath(b, p);
            using (Pen ring = new Pen(Color.FromArgb(225, 245, 250, 255), 2.4f))
            {
                ring.StartCap = LineCap.Round; ring.EndCap = LineCap.Round;
                g.DrawArc(ring, 8, 17, Width - 17, Height - 29, 195, 230);
                g.DrawArc(ring, 8, 17, Width - 17, Height - 29, 15, 150);
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(224, 255, 255))) g.FillEllipse(b, 11, 18, 17, 17);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(64, 24, 54))) g.FillEllipse(b, 31, 28, 15, 15);
            using (Pen halo = new Pen(Color.FromArgb(170, 255, 255), 1.3f)) g.DrawEllipse(halo, 31, 28, 15, 15);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 236, 176))) g.FillEllipse(b, Width - 15, 8, 5, 5);
        }
    }

    internal static class UiFont
    {
        public static Font Make(float size, bool bold)
        {
            return new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        }
        public static Font Latin(float size, bool bold)
        {
            return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        }
    }
}
