/*
    Zeight Portrait Manager
    Vector icons drawn at the control's current size, so they stay sharp at every window
    scale and follow the theme colors. The theme font (BebasNeue) has no emoji, and GDI
    does not fall back to an emoji font for it, so glyph icons like 🔍 render as boxes.
*/
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PortraitManager
{
    internal enum UiIcon { ZoomIn, ZoomOut, ZoomReset, SingleView, SideBySide, Magnify, Folder, Globe, Refresh, ExtractAll, ExtractSelected, FullLength, HalfLength, Head, HeadAlt, MenuMarker,
                           ChevronLeft, ChevronRight, Plus, Cross, Pencil, Check, Mouse }

    internal static class UiIcons
    {
        // Icon edge as a share of the smaller side of the bounds.
        private const float Fill = 0.62f;

        public static void Draw(Graphics g, UiIcon icon, Rectangle bounds, Color color, float fill = Fill)
        {
            float size = Math.Min(bounds.Width, bounds.Height) * fill;
            if (size < 4) return;
            var box = new RectangleF(bounds.X + (bounds.Width - size) / 2f, bounds.Y + (bounds.Height - size) / 2f, size, size);
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // Single-stroke marks stand next to bold capitals, so they get a heavier line.
            bool mark = icon == UiIcon.ChevronLeft || icon == UiIcon.ChevronRight || icon == UiIcon.Plus
                     || icon == UiIcon.Cross || icon == UiIcon.Check;
            float stroke = Math.Max(1.4f, size * (mark ? 0.16f : 0.09f));
            using (var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var brush = new SolidBrush(color))
            {
                // + < > and ✕ stand for typed symbols: square ends and a sharp point, like Bebas Neue's strokes.
                if (icon == UiIcon.ChevronLeft || icon == UiIcon.ChevronRight || icon == UiIcon.Plus || icon == UiIcon.Cross)
                {
                    pen.StartCap = LineCap.Flat;
                    pen.EndCap = LineCap.Flat;
                    pen.LineJoin = LineJoin.Miter;
                }
                switch (icon)
                {
                    case UiIcon.ZoomIn:
                    case UiIcon.ZoomOut:
                        Magnifier(g, pen, box, icon == UiIcon.ZoomIn ? true : (bool?)false);
                        break;
                    case UiIcon.Magnify:
                        Magnifier(g, pen, box, null);
                        break;
                    case UiIcon.ZoomReset:
                        Reset(g, pen, brush, box);
                        break;
                    case UiIcon.SingleView:
                        Portraits(g, brush, bounds, new[] { 1f });
                        break;
                    case UiIcon.SideBySide:
                        Portraits(g, brush, bounds, new[] { 1f, 0.72f, 0.5f });
                        break;
                    case UiIcon.Folder:
                        Folder(g, pen, box);
                        break;
                    case UiIcon.Globe:
                        Globe(g, pen, box);
                        break;
                    case UiIcon.Refresh:
                        Refresh(g, pen, brush, box);
                        break;
                    case UiIcon.ExtractAll:
                    case UiIcon.ExtractSelected:
                        Quadrants(g, pen, brush, box, icon == UiIcon.ExtractAll);
                        break;
                    case UiIcon.FullLength:
                    case UiIcon.HalfLength:
                    case UiIcon.Head:
                    case UiIcon.HeadAlt:
                        Person(g, pen, brush, bounds, fill, icon);
                        break;
                    case UiIcon.MenuMarker:
                        Marker(g, pen, brush, box);
                        break;
                    case UiIcon.ChevronLeft:
                    case UiIcon.ChevronRight:
                        Chevron(g, pen, box, icon == UiIcon.ChevronRight);
                        break;
                    case UiIcon.Plus:
                        g.DrawLine(pen, box.X + size * 0.15f, box.Y + size / 2f, box.Right - size * 0.15f, box.Y + size / 2f);
                        g.DrawLine(pen, box.X + size / 2f, box.Y + size * 0.15f, box.X + size / 2f, box.Bottom - size * 0.15f);
                        break;
                    case UiIcon.Cross:
                        g.DrawLine(pen, box.X + size * 0.2f, box.Y + size * 0.2f, box.Right - size * 0.2f, box.Bottom - size * 0.2f);
                        g.DrawLine(pen, box.Right - size * 0.2f, box.Y + size * 0.2f, box.X + size * 0.2f, box.Bottom - size * 0.2f);
                        break;
                    case UiIcon.Pencil:
                        Pencil(g, pen, brush, box);
                        break;
                    case UiIcon.Check:
                        g.DrawLines(pen, new[] { new PointF(box.X + size * 0.12f, box.Y + size * 0.55f),
                                                 new PointF(box.X + size * 0.4f, box.Y + size * 0.8f),
                                                 new PointF(box.Right - size * 0.1f, box.Y + size * 0.22f) });
                        break;
                    case UiIcon.Mouse:
                        Mouse(g, pen, box);
                        break;
                }
            }
            g.Restore(state);
        }

        // Paints the icon over a flat button whose Text is empty. Colors follow
        // ForeColor, so the hover inversion of the portrait buttons applies.
        // Also used for labels standing in for buttons, such as the path page's arrows.
        public static void Attach(Control button, UiIcon icon, string accessibleName = null, float fill = Fill)
        {
            button.Text = string.Empty;
            if (accessibleName != null) button.AccessibleName = accessibleName;
            button.Paint -= PaintAttached;
            button.Paint += PaintAttached;
            Icons[button] = icon;
            Fills[button] = fill;
            button.Disposed -= Forget;
            button.Disposed += Forget;
            button.Invalidate();
        }

        private static readonly System.Collections.Generic.Dictionary<Control, UiIcon> Icons =
            new System.Collections.Generic.Dictionary<Control, UiIcon>();
        private static readonly System.Collections.Generic.Dictionary<Control, float> Fills =
            new System.Collections.Generic.Dictionary<Control, float>();

        private static void Forget(object sender, EventArgs e)
        {
            Icons.Remove((Control)sender);
            Fills.Remove((Control)sender);
        }

        private static void PaintAttached(object sender, PaintEventArgs e)
        {
            var button = (Control)sender;
            if (!Icons.TryGetValue(button, out UiIcon icon)) return;
            float fill = Fills.TryGetValue(button, out float f) ? f : Fill;
            Rectangle area = new Rectangle(button.Padding.Left, button.Padding.Top,
                                           button.ClientSize.Width - button.Padding.Horizontal, button.ClientSize.Height - button.Padding.Vertical);
            Draw(e.Graphics, icon, area, button.ForeColor, fill);
        }

        // An open angle pointing left (‹, <, ❮) or right (›, >, ❯).
        private static void Chevron(Graphics g, Pen pen, RectangleF box, bool right)
        {
            float s = box.Width, x0 = box.X + s * (right ? 0.32f : 0.68f), x1 = box.X + s * (right ? 0.68f : 0.32f);
            g.DrawLines(pen, new[] { new PointF(x0, box.Y + s * 0.12f), new PointF(x1, box.Y + s * 0.5f), new PointF(x0, box.Bottom - s * 0.12f) });
        }

        // A pencil at 45°, tip at the bottom left (✎).
        // A diagonal outline reads thinner than a straight one of the same width, and this icon sits in
        // smaller text than the folder and globe, so it gets a heavier line, a wider body and a solid point.
        private static void Pencil(Graphics g, Pen pen, Brush brush, RectangleF box)
        {
            float s = box.Width, w = s * 0.2f;
            pen.Width = Math.Max(1.6f, s * 0.14f);
            pen.LineJoin = LineJoin.Miter;
            var state = g.Save();
            g.TranslateTransform(box.X + s / 2f, box.Y + s / 2f);
            g.RotateTransform(45f);
            float len = s * 1.08f, top = -len / 2f + pen.Width / 2f, tip = len / 2f, tipStart = tip - s * 0.34f;
            g.DrawPolygon(pen, new[]
            {
                new PointF(-w, top), new PointF(w, top), new PointF(w, tipStart),
                new PointF(0, tip), new PointF(-w, tipStart),
            });
            g.DrawLine(pen, -w, top + s * 0.22f, w, top + s * 0.22f);
            // The graphite: the last third of the point, filled.
            float k = 0.38f;
            g.FillPolygon(brush, new[]
            {
                new PointF(-w * k, tip - (tip - tipStart) * k), new PointF(w * k, tip - (tip - tipStart) * k), new PointF(0, tip),
            });
            g.Restore(state);
        }

        // A computer mouse with its two buttons (🖱).
        private static void Mouse(Graphics g, Pen pen, RectangleF box)
        {
            float s = box.Width, w = s * 0.62f, inset = pen.Width / 2f;
            var body = new RectangleF(box.X + (s - w) / 2f, box.Y + inset, w, s - 2 * inset);
            using (var path = Rounded(body, w * 0.48f)) g.DrawPath(pen, path);
            float split = body.Y + body.Height * 0.42f, cx = body.X + w / 2f;
            g.DrawLine(pen, body.X, split, body.Right, split);
            g.DrawLine(pen, cx, body.Y, cx, split);
        }

        // plus: true draws +, false draws −, null draws a plain lens.
        private static void Magnifier(Graphics g, Pen pen, RectangleF box, bool? plus)
        {
            float s = box.Width;
            float r = s * 0.31f;
            var c = new PointF(box.X + s * 0.42f, box.Y + s * 0.42f);
            g.DrawEllipse(pen, c.X - r, c.Y - r, 2 * r, 2 * r);

            float d = (float)(r / Math.Sqrt(2));
            using (var handle = (Pen)pen.Clone())
            {
                handle.Width = pen.Width * 1.5f;
                g.DrawLine(handle, c.X + d + pen.Width * 0.3f, c.Y + d + pen.Width * 0.3f, box.Right - s * 0.06f, box.Bottom - s * 0.06f);
            }

            if (plus == null) return;
            float arm = r * 0.5f;
            g.DrawLine(pen, c.X - arm, c.Y, c.X + arm, c.Y);
            if (plus == true) g.DrawLine(pen, c.X, c.Y - arm, c.X, c.Y + arm);
        }

        // An open circle with an arrowhead at the top pointing counter-clockwise (↺).
        private static void Reset(Graphics g, Pen pen, Brush brush, RectangleF box)
        {
            float s = box.Width;
            float r = s * 0.36f;
            var c = new PointF(box.X + s / 2f, box.Y + s / 2f + s * 0.03f);
            const float start = -70f, sweep = 285f;
            g.DrawArc(pen, c.X - r, c.Y - r, 2 * r, 2 * r, start, sweep);

            double a = start * Math.PI / 180;
            var tip = new PointF(c.X + r * (float)Math.Cos(a), c.Y + r * (float)Math.Sin(a));
            // Counter-clockwise tangent on screen (y grows downwards).
            var dir = new PointF((float)Math.Sin(a), -(float)Math.Cos(a));
            var normal = new PointF(-dir.Y, dir.X);
            float h = s * 0.26f;
            var head = new[]
            {
                new PointF(tip.X + dir.X * h * 0.55f, tip.Y + dir.Y * h * 0.55f),
                new PointF(tip.X - dir.X * h * 0.45f + normal.X * h * 0.5f, tip.Y - dir.Y * h * 0.45f + normal.Y * h * 0.5f),
                new PointF(tip.X - dir.X * h * 0.45f - normal.X * h * 0.5f, tip.Y - dir.Y * h * 0.45f - normal.Y * h * 0.5f),
            };
            g.FillPolygon(brush, head);
        }

        // Portrait cards (width : height = 0.72) standing on one baseline, tallest first.
        // Uses the whole bounds, not a square, so a row of cards stays legible in a wide segment.
        private static void Portraits(Graphics g, Brush brush, Rectangle bounds, float[] heights)
        {
            const float aspect = 0.72f, gapShare = 0.14f;
            float sum = 0;
            foreach (float h in heights) sum += h;
            float span = aspect * sum + gapShare * (heights.Length - 1);   // row width per unit of card height
            float tallest = Math.Min(bounds.Height * 0.62f, bounds.Width * 0.7f / span);
            if (tallest < 4) return;
            float x = bounds.X + (bounds.Width - tallest * span) / 2f;
            float baseline = bounds.Y + (bounds.Height + tallest) / 2f;
            float radius = Math.Max(1f, tallest * 0.08f);
            foreach (float h in heights)
            {
                float height = tallest * h, width = tallest * h * aspect;
                using (var path = Rounded(new RectangleF(x, baseline - height, width, height), radius))
                    g.FillPath(brush, path);
                x += width + tallest * gapShare;
            }
        }

        // Outline folder with a tab on the top left (📁).
        private static void Folder(Graphics g, Pen pen, RectangleF box)
        {
            float s = box.Width, x = box.X, y = box.Y, h = pen.Width / 2f;
            using (var path = new GraphicsPath())
            {
                path.AddLine(x + h, y + s * 0.86f, x + h, y + s * 0.14f);
                path.AddLine(x + h, y + s * 0.14f, x + s * 0.38f, y + s * 0.14f);
                path.AddLine(x + s * 0.38f, y + s * 0.14f, x + s * 0.48f, y + s * 0.27f);
                path.AddLine(x + s * 0.48f, y + s * 0.27f, x + s - h, y + s * 0.27f);
                path.AddLine(x + s - h, y + s * 0.27f, x + s - h, y + s * 0.86f);
                path.CloseFigure();
                g.DrawPath(pen, path);
            }
            g.DrawLine(pen, x + h, y + s * 0.38f, x + s - h, y + s * 0.38f);
        }

        // Circle with a meridian and three parallels (🌐).
        private static void Globe(Graphics g, Pen pen, RectangleF box)
        {
            float s = box.Width, r = s / 2f - pen.Width / 2f;
            var c = new PointF(box.X + s / 2f, box.Y + s / 2f);
            g.DrawEllipse(pen, c.X - r, c.Y - r, 2 * r, 2 * r);
            g.DrawEllipse(pen, c.X - r * 0.45f, c.Y - r, r * 0.9f, 2 * r);
            g.DrawLine(pen, c.X - r, c.Y, c.X + r, c.Y);
            float d = r * 0.5f, half = (float)Math.Sqrt(r * r - d * d);
            g.DrawLine(pen, c.X - half, c.Y - d, c.X + half, c.Y - d);
            g.DrawLine(pen, c.X - half, c.Y + d, c.X + half, c.Y + d);
        }

        // Rounded square holding two arrows chasing each other clockwise (🔄).
        private static void Refresh(Graphics g, Pen pen, Brush brush, RectangleF box)
        {
            float s = box.Width, inset = pen.Width / 2f;
            using (var frame = Rounded(new RectangleF(box.X + inset, box.Y + inset, s - 2 * inset, s - 2 * inset), s * 0.18f))
                g.DrawPath(pen, frame);
            var c = new PointF(box.X + s / 2f, box.Y + s / 2f);
            float r = s * 0.24f, h = s * 0.17f;
            foreach (float start in new[] { 200f, 20f })
            {
                const float sweep = 125f;
                g.DrawArc(pen, c.X - r, c.Y - r, 2 * r, 2 * r, start, sweep);
                double a = (start + sweep) * Math.PI / 180;
                var tip = new PointF(c.X + r * (float)Math.Cos(a), c.Y + r * (float)Math.Sin(a));
                // Clockwise tangent on screen (y grows downwards).
                var dir = new PointF(-(float)Math.Sin(a), (float)Math.Cos(a));
                var normal = new PointF(-dir.Y, dir.X);
                g.FillPolygon(brush, new[]
                {
                    new PointF(tip.X + dir.X * h * 0.6f, tip.Y + dir.Y * h * 0.6f),
                    new PointF(tip.X - dir.X * h * 0.4f + normal.X * h * 0.55f, tip.Y - dir.Y * h * 0.4f + normal.Y * h * 0.55f),
                    new PointF(tip.X - dir.X * h * 0.4f - normal.X * h * 0.55f, tip.Y - dir.Y * h * 0.4f - normal.Y * h * 0.55f),
                });
            }
        }

        // Four squares: all filled (▉, everything) or top-right and bottom-left filled (▞, a selection).
        private static void Quadrants(Graphics g, Pen pen, Brush brush, RectangleF box, bool all)
        {
            float s = box.Width, gap = s * 0.14f, cell = (s - gap) / 2f, inset = pen.Width / 2f;
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 2; col++)
                {
                    var r = new RectangleF(box.X + col * (cell + gap), box.Y + row * (cell + gap), cell, cell);
                    if (all || row != col) g.FillRectangle(brush, r);
                    else g.DrawRectangle(pen, r.X + inset, r.Y + inset, r.Width - 2 * inset, r.Height - 2 * inset);
                }
        }

        // A portrait frame with a figure seen from ever closer: full length (⍞), half length (⌻),
        // the head (⌼), and the head in a double frame for a second small slot (▣).
        // Uses the full height of the bounds, the frame being taller than wide.
        private static void Person(Graphics g, Pen pen, Brush brush, Rectangle bounds, float fill, UiIcon icon)
        {
            float h = bounds.Height * fill, w = h * 0.76f;
            if (w > bounds.Width * fill) { w = bounds.Width * fill; h = w / 0.76f; }
            if (h < 6) return;
            float stroke = Math.Max(1f, h * 0.075f);
            pen.Width = stroke;
            var frame = new RectangleF(bounds.X + (bounds.Width - w) / 2f + stroke / 2f, bounds.Y + (bounds.Height - h) / 2f + stroke / 2f,
                                       w - stroke, h - stroke);
            using (var path = Rounded(frame, Math.Max(1f, h * 0.08f))) g.DrawPath(pen, path);

            var inner = RectangleF.Inflate(frame, -stroke * 1.25f, -stroke * 1.25f);
            if (icon == UiIcon.HeadAlt)
            {
                using (var thin = (Pen)pen.Clone())
                {
                    thin.Width = stroke * 0.6f;
                    g.DrawRectangle(thin, inner.X, inner.Y, inner.Width, inner.Height);
                }
                inner = RectangleF.Inflate(inner, -stroke * 1.1f, -stroke * 1.1f);
            }
            if (inner.Height < 3) return;

            // The figure in units of its height: head on top, torso, two legs.
            float scale, top;
            switch (icon)
            {
                case UiIcon.FullLength: scale = inner.Height * 0.9f; top = inner.Height * 0.06f; break;
                case UiIcon.HalfLength: scale = inner.Height * 1.5f; top = inner.Height * 0.12f; break;
                default: scale = inner.Height * 3f; top = inner.Height * 0.1f; break;
            }
            float cx = inner.X + inner.Width / 2f, y0 = inner.Y + top;
            var state = g.Save();
            g.SetClip(inner);
            float headR = 0.12f * scale;
            g.FillEllipse(brush, cx - headR, y0, 2 * headR, 2 * headR);
            float torsoTop = y0 + 0.27f * scale, torsoW = 0.5f * scale;
            float torsoH = (icon == UiIcon.FullLength ? 0.36f : 0.6f) * scale;
            float r = Math.Min(torsoW * 0.36f, torsoH / 2f);
            // Torso and legs are one outline, so no anti-aliased seam shows where the legs join.
            using (var body = new GraphicsPath())
            {
                var t = new RectangleF(cx - torsoW / 2f, torsoTop, torsoW, torsoH);
                body.AddArc(t.X, t.Y, 2 * r, 2 * r, 180, 90);
                body.AddArc(t.Right - 2 * r, t.Y, 2 * r, 2 * r, 270, 90);
                if (icon == UiIcon.FullLength)
                {
                    float legW = 0.18f * scale, gap = 0.06f * scale, feet = y0 + 0.99f * scale;
                    float outer = gap / 2f + legW, inner2 = gap / 2f;
                    body.AddLines(new[]
                    {
                        new PointF(t.Right, t.Y + r), new PointF(t.Right, t.Bottom),
                        new PointF(cx + outer, t.Bottom), new PointF(cx + outer, feet),
                        new PointF(cx + inner2, feet), new PointF(cx + inner2, t.Bottom + 0.04f * scale),
                        new PointF(cx - inner2, t.Bottom + 0.04f * scale), new PointF(cx - inner2, feet),
                        new PointF(cx - outer, feet), new PointF(cx - outer, t.Bottom),
                        new PointF(t.X, t.Bottom),
                    });
                }
                else
                {
                    body.AddLine(t.Right, t.Y + r, t.Right, t.Bottom);
                    body.AddLine(t.Right, t.Bottom, t.X, t.Bottom);
                }
                body.CloseFigure();
                g.FillPath(brush, body);
            }
            g.Restore(state);
        }

        // A diamond outline holding a smaller filled diamond (◈).
        private static void Marker(Graphics g, Pen pen, Brush brush, RectangleF box)
        {
            float s = box.Width, cx = box.X + s / 2f, cy = box.Y + s / 2f;
            pen.Width = Math.Max(1.2f, s * 0.1f);
            float r = s / 2f - pen.Width / 2f, k = r * 0.42f;
            g.DrawPolygon(pen, new[] { new PointF(cx, cy - r), new PointF(cx + r, cy), new PointF(cx, cy + r), new PointF(cx - r, cy) });
            g.FillPolygon(brush, new[] { new PointF(cx, cy - k), new PointF(cx + k, cy), new PointF(cx, cy + k), new PointF(cx - k, cy) });
        }

        // ---- An icon before the text ------------------------------------------------------------
        // The slot tabs ("⍞ Full") and the hovered menu items ("◈BROWSE") start with a symbol that
        // only font fallback draws. An attached label swaps that symbol for blank space, which it
        // still lays out and draws as text, and a vector icon is painted in that space.

        private static readonly System.Collections.Generic.Dictionary<Control, UiIcon> Leading =
            new System.Collections.Generic.Dictionary<Control, UiIcon>();

        internal static UiIcon? IconForSymbol(char symbol)
        {
            switch (symbol)
            {
                case '⍞': return UiIcon.FullLength;
                case '⌻': return UiIcon.HalfLength;
                case '⌼': return UiIcon.Head;
                case '▣': return UiIcon.HeadAlt;
                case '◈': return UiIcon.MenuMarker;
                case '✓': return UiIcon.Check;
                default: return null;
            }
        }

        // The words of a label without its leading symbol or the blank space that replaced it.
        internal static string WithoutLeadingIcon(string text) =>
            (text ?? string.Empty).TrimStart('✓', '⍞','⌻', '⌼', '▣', '◈', ' ', ' ', ' ');

        public static void AttachLeading(Label label)
        {
            label.TextChanged -= SwapLeadingSymbol;
            label.TextChanged += SwapLeadingSymbol;
            label.Paint -= PaintLeading;
            label.Paint += PaintLeading;
            label.FontChanged -= RefreshGap;
            label.FontChanged += RefreshGap;
            label.Disposed -= ForgetLeading;
            label.Disposed += ForgetLeading;
            SwapLeadingSymbol(label, EventArgs.Empty);
        }

        private static void ForgetLeading(object sender, EventArgs e) => Leading.Remove((Control)sender);

        private static void SwapLeadingSymbol(object sender, EventArgs e)
        {
            var label = (Label)sender;
            string text = label.Text ?? string.Empty;
            UiIcon? icon = text.Length > 0 ? IconForSymbol(text[0]) : null;
            if (icon == null)
            {
                if (!text.StartsWith(" ", StringComparison.Ordinal)) Leading.Remove(label);
                return;
            }
            Leading[label] = icon.Value;
            string rest = WithoutLeadingIcon(text);
            label.AccessibleName = rest;
            label.Text = GapFor(label.Font, icon.Value) + rest;   // raises TextChanged again; the blank space is not a symbol
        }

        // The cyrillic theme font has wider spaces than the latin one; the space keeps the same width in em either way.
        private static string GapFor(Font font, UiIcon icon)
        {
            const TextFormatFlags tight = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int space = TextRenderer.MeasureText(" a", font, Size.Empty, tight).Width - TextRenderer.MeasureText("a", font, Size.Empty, tight).Width;
            float em = font.SizeInPoints * 96f / 72f;
            float width = icon == UiIcon.MenuMarker ? 0.85f : icon == UiIcon.Check ? 1.3f : 1.08f;   // in em
            int count = space <= 0 ? 5 : (int)Math.Ceiling(em * width / space);
            return new string(' ', Math.Max(2, Math.Min(12, count)));
        }

        // The window scale changes the font, but not the share of a space in it; a new family can.
        private static void RefreshGap(object sender, EventArgs e)
        {
            var label = (Label)sender;
            if (!Leading.ContainsKey(label)) return;
            string gap = GapFor(label.Font, Leading[label]);
            string rest = WithoutLeadingIcon(label.Text);
            if (label.Text != gap + rest) label.Text = gap + rest;
        }

        private static void PaintLeading(object sender, PaintEventArgs e)
        {
            var label = (Label)sender;
            if (!Leading.TryGetValue(label, out UiIcon icon)) return;
            string rest = WithoutLeadingIcon(label.Text);
            if (rest.Length == label.Text.Length) return;
            Graphics g = e.Graphics;
            Font font = label.Font;
            const TextFormatFlags tight = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            const TextFormatFlags padded = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int full = TextRenderer.MeasureText(g, label.Text, font, Size.Empty, tight).Width;
            int words = rest.Length == 0 ? 0 : TextRenderer.MeasureText(g, rest, font, Size.Empty, tight).Width;
            int gap = full - words;
            int sidePad = (TextRenderer.MeasureText(g, label.Text, font, Size.Empty, padded).Width - full) / 2;

            var area = new Rectangle(label.Padding.Left, label.Padding.Top,
                                     label.ClientSize.Width - label.Padding.Horizontal, label.ClientSize.Height - label.Padding.Vertical);
            const ContentAlignment center = ContentAlignment.TopCenter | ContentAlignment.MiddleCenter | ContentAlignment.BottomCenter;
            const ContentAlignment right = ContentAlignment.TopRight | ContentAlignment.MiddleRight | ContentAlignment.BottomRight;
            const ContentAlignment middle = ContentAlignment.MiddleLeft | ContentAlignment.MiddleCenter | ContentAlignment.MiddleRight;
            const ContentAlignment bottom = ContentAlignment.BottomLeft | ContentAlignment.BottomCenter | ContentAlignment.BottomRight;
            ContentAlignment a = label.TextAlign;
            int x = (a & center) != 0 ? area.X + (area.Width - full) / 2
                  : (a & right) != 0 ? area.Right - sidePad - full
                  : area.X + sidePad;
            int lineTop = (a & middle) != 0 ? area.Y + (area.Height - font.Height) / 2
                        : (a & bottom) != 0 ? area.Bottom - font.Height
                        : area.Y;

            // Center the icon on the capitals, as for a trailing icon.
            float em = font.SizeInPoints * g.DpiY / 72f;
            FontFamily family = font.FontFamily;
            float ascent = em * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
            float centerY = lineTop + ascent - em * 0.35f;
            // The icon takes most of the space; the rest separates it from the words.
            int room = (int)Math.Round(gap * 0.86f);
            float share = icon == UiIcon.MenuMarker ? 0.62f : icon == UiIcon.Check ? 0.85f : 0.92f;
            int size = Math.Min(room, (int)Math.Round(em * share));
            int iconX = x + (room - size) / 2;
            var iconBounds = new Rectangle(iconX, (int)Math.Round(centerY - size / 2f), size, size);
            Draw(g, icon, iconBounds, label.ForeColor, 1f);
        }

        // ---- Text with an icon before or after it -------------------------------------------------
        // Strings such as "Choose 📁", "< Back" or "Create +" carry a symbol the theme font lacks or
        // draws as plain punctuation. A control attached here keeps its Text (code and accessibility
        // read it) but paints the words itself, wrapped and centered as a flat button would, with a
        // vector icon in place of a known leading or trailing symbol (SymbolIcon). A control whose
        // text has no known symbol only takes over painting while disabled, to draw it dimmed.

        // The icon that stands for a symbol token in a string, if any.
        internal static UiIcon? SymbolIcon(string token)
        {
            switch ((token ?? string.Empty).Replace("️", string.Empty))
            {
                case "<": case "‹": case "❮": return UiIcon.ChevronLeft;
                case ">": case "›": case "❯": return UiIcon.ChevronRight;
                case "+": return UiIcon.Plus;
                case "✕": case "×": case "✖": return UiIcon.Cross;
                case "✎": case "✏": return UiIcon.Pencil;
                case "✓": case "✔": return UiIcon.Check;
                case "📁": return UiIcon.Folder;
                case "🌐": return UiIcon.Globe;
                case "🔄": return UiIcon.Refresh;
                case "▉": return UiIcon.ExtractAll;
                case "▞": return UiIcon.ExtractSelected;
                case "🖱": return UiIcon.Mouse;
                default: return null;
            }
        }

        // Icon edge in em: thin marks are drawn a little smaller to match the weight of the capitals.
        private static float IconEm(UiIcon icon)
        {
            switch (icon)
            {
                case UiIcon.Plus: case UiIcon.Cross: case UiIcon.ChevronLeft: case UiIcon.ChevronRight: return 0.6f;
                case UiIcon.Pencil: return 0.78f;
                default: return 0.7f;
            }
        }

        // One centered line in which any known symbol token ("LMB 🖱️ RMB") is drawn as its icon.
        // Spaces are kept as written, so a double space still reads as a wider gap.
        public static void DrawCenteredLine(Graphics g, string text, Font font, Rectangle area, Color color)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int Measure(string s) => s.Length == 0 ? 0 : TextRenderer.MeasureText(g, s, font, Size.Empty, flags).Width;
            int space = Math.Max(1, Measure("a a") - Measure("aa"));
            float em = font.SizeInPoints * g.DpiY / 72f;

            // Words and icons, each with the number of spaces written before it.
            int iconSize = Math.Max(6, (int)Math.Round(em * 0.8f));
            var words = new System.Collections.Generic.List<string>();
            var icons = new System.Collections.Generic.List<UiIcon?>();
            var gaps = new System.Collections.Generic.List<int>();
            int pending = 0;
            foreach (string token in (text ?? string.Empty).Replace("\r", string.Empty).Replace('\n', ' ').Split(' '))
            {
                if (token.Length == 0) { pending++; continue; }
                gaps.Add(words.Count == 0 ? 0 : pending + 1);
                icons.Add(SymbolIcon(token));
                words.Add(token);
                pending = 0;
            }
            int total = 0;
            for (int i = 0; i < words.Count; i++)
                total += gaps[i] * space + (icons[i] != null ? iconSize : Measure(words[i]));

            FontFamily family = font.FontFamily;
            float ascent = em * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
            int y = area.Top + (area.Height - font.Height) / 2;
            float centerY = y + ascent - em * 0.35f;
            int x = area.Left + (area.Width - total) / 2;
            for (int i = 0; i < words.Count; i++)
            {
                x += gaps[i] * space;
                if (icons[i] != null)
                {
                    Draw(g, icons[i].Value, new Rectangle(x, (int)Math.Round(centerY - iconSize / 2f), iconSize, iconSize), color, 1f);
                    x += iconSize;
                }
                else
                {
                    TextRenderer.DrawText(g, words[i], font, new Point(x, y), color, flags);
                    x += Measure(words[i]);
                }
            }
        }

        // The words of a label without a leading symbol, and the symbol's icon if it is a known one.
        internal static string WithoutLeadingSymbol(string text, out UiIcon? icon)
        {
            icon = null;
            string trimmed = (text ?? string.Empty).TrimStart();
            int cut = trimmed.IndexOfAny(new[] { ' ', '\n', '\r' });
            string first = cut < 0 ? trimmed : trimmed.Substring(0, cut);
            icon = SymbolIcon(first);
            if (icon == null) return text ?? string.Empty;
            return cut < 0 ? string.Empty : trimmed.Substring(cut).TrimStart(' ');
        }

        private sealed class Painted
        {
            public UiIcon? Icon;
            public bool Hovered;
        }

        private static readonly System.Collections.Generic.Dictionary<Control, Painted> PaintedText =
            new System.Collections.Generic.Dictionary<Control, Painted>();

        // icon overrides the icon for a trailing symbol; null maps the symbol itself (SymbolIcon).
        public static void AttachText(Control control, UiIcon? icon = null)
        {
            if (PaintedText.TryGetValue(control, out Painted known))
            {
                known.Icon = icon;
                control.Invalidate();
                return;
            }
            var state = new Painted { Icon = icon };
            PaintedText[control] = state;
            control.Paint += PaintText;
            control.MouseEnter += (s, e) => { state.Hovered = true; control.Invalidate(); };
            control.MouseLeave += (s, e) => { state.Hovered = false; control.Invalidate(); };
            control.TextChanged += (s, e) => control.Invalidate();
            control.EnabledChanged += (s, e) => { state.Hovered = false; control.Invalidate(); };
            control.Disposed += (s, e) => PaintedText.Remove(control);
            control.Invalidate();
        }

        // The words of a label without a trailing emoji or symbol, and whether one was there.
        internal static string WithoutTrailingSymbol(string text, out bool hadSymbol)
        {
            hadSymbol = false;
            string trimmed = (text ?? string.Empty).TrimEnd();
            int cut = trimmed.LastIndexOfAny(new[] { ' ', '\n' });
            string last = trimmed.Substring(cut + 1);
            if (last.Length == 0) return trimmed;
            foreach (char ch in last)
                if (char.IsLetterOrDigit(ch)) return trimmed;
            hadSymbol = true;
            return cut < 0 ? string.Empty : trimmed.Substring(0, cut).TrimEnd();
        }

        internal static Color Dimmed(Color fore, Color back) =>
            Color.FromArgb((fore.R * 2 + back.R * 3) / 5, (fore.G * 2 + back.G * 3) / 5, (fore.B * 2 + back.B * 3) / 5);

        private static Color SurfaceBehind(Control c)
        {
            for (Control p = c; p != null; p = p.Parent)
                if (p.BackColor.A == 255) return p.BackColor;
            return Color.Black;
        }

        private static void PaintText(object sender, PaintEventArgs e)
        {
            var c = (Control)sender;
            if (!PaintedText.TryGetValue(c, out Painted state)) return;
            string words = WithoutLeadingSymbol(c.Text, out UiIcon? lead);
            string trimmed = WithoutTrailingSymbol(words, out bool hadSymbol);
            UiIcon? trail = null;
            if (hadSymbol)
            {
                string token = words.TrimEnd().Substring(trimmed.Length).Trim();
                trail = state.Icon ?? SymbolIcon(token);
                if (trail != null) words = trimmed;
            }
            if (lead == null && trail == null && c.Enabled) return;

            var button = c as ButtonBase;
            Color back = SurfaceBehind(c);
            if (button != null && state.Hovered && c.Enabled && !button.FlatAppearance.MouseOverBackColor.IsEmpty)
                back = button.FlatAppearance.MouseOverBackColor;
            Color fore = c.Enabled ? c.ForeColor : Dimmed(c.ForeColor, back);

            Graphics g = e.Graphics;
            Rectangle area = c.ClientRectangle;
            using (var b = new SolidBrush(back)) g.FillRectangle(b, area);
            if (button != null && button.FlatStyle == FlatStyle.Flat && button.FlatAppearance.BorderSize > 0)
            {
                Color border = button.FlatAppearance.BorderColor.IsEmpty ? button.ForeColor : button.FlatAppearance.BorderColor;
                if (!c.Enabled) border = Dimmed(border, back);
                int w = button.FlatAppearance.BorderSize;
                ControlPaint.DrawBorder(g, area, border, w, ButtonBorderStyle.Solid, border, w, ButtonBorderStyle.Solid,
                                        border, w, ButtonBorderStyle.Solid, border, w, ButtonBorderStyle.Solid);
                area.Inflate(-w - 3, -w - 3);
            }
            area = new Rectangle(area.X + c.Padding.Left, area.Y + c.Padding.Top,
                                 area.Width - c.Padding.Horizontal, area.Height - c.Padding.Vertical);

            DrawWordsAndIcon(g, c.Font, words, lead, trail, area, fore);
        }

        private static void DrawWordsAndIcon(Graphics g, Font font, string text, UiIcon? lead, UiIcon? icon, Rectangle area, Color color)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int Measure(string s) => s.Length == 0 ? 0 : TextRenderer.MeasureText(g, s, font, Size.Empty, flags).Width;
            int space = Math.Max(1, Measure("a a") - Measure("aa"));
            float em = font.SizeInPoints * g.DpiY / 72f;
            int iconSize = icon == null ? 0 : Math.Max(6, (int)Math.Round(em * IconEm(icon.Value)));
            int leadSize = lead == null ? 0 : Math.Max(6, (int)Math.Round(em * IconEm(lead.Value)));
            int lineHeight = font.Height;

            // Greedy wrap, the icon counting as one more word, as the emoji did.
            var lines = new System.Collections.Generic.List<string>();
            var widths = new System.Collections.Generic.List<int>();
            int iconLine = -1;
            foreach (string paragraph in text.Replace("\r", string.Empty).Split('\n'))
            {
                string line = string.Empty;
                foreach (string word in paragraph.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Measure(candidate) > area.Width) { lines.Add(line); line = word; }
                    else line = candidate;
                }
                lines.Add(line);
            }
            for (int i = 0; i < lines.Count; i++) widths.Add(Measure(lines[i]));
            if (icon != null)
            {
                int last = lines.Count - 1;
                int withIcon = widths[last] + (widths[last] > 0 ? space : 0) + iconSize;
                if (withIcon <= area.Width || widths[last] == 0) { iconLine = last; widths[last] = withIcon; }
                else
                {
                    // Never leave the icon alone on a line: it takes the last word along with it.
                    int cut = lines[last].LastIndexOf(' ');
                    string carried = cut < 0 ? string.Empty : lines[last].Substring(cut + 1);
                    if (cut >= 0)
                    {
                        lines[last] = lines[last].Substring(0, cut);
                        widths[last] = Measure(lines[last]);
                    }
                    lines.Add(carried);
                    int carriedWidth = Measure(carried);
                    widths.Add(carriedWidth + (carriedWidth > 0 ? space : 0) + iconSize);
                    iconLine = lines.Count - 1;
                }
            }

            int leadShift = lead == null ? 0 : leadSize + (widths[0] > 0 ? space : 0);
            widths[0] += leadShift;

            // A short button (the compact window) may not hold every line at the font's full line
            // height, which leaves room for accents; then lines move closer, down to one em.
            if (lines.Count > 1 && lines.Count * lineHeight > area.Height)
                lineHeight = Math.Max((int)Math.Ceiling(em), area.Height / lines.Count);

            FontFamily family = font.FontFamily;
            float ascent = em * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
            int top = area.Top + (area.Height - lines.Count * lineHeight) / 2;
            for (int i = 0; i < lines.Count; i++)
            {
                int x = area.Left + (area.Width - widths[i]) / 2, y = top + i * lineHeight;
                // Center icons on the capitals: from the baseline up about a third of the em.
                float centerY = y + ascent - em * 0.35f;
                if (i == 0 && lead != null)
                {
                    Draw(g, lead.Value, new Rectangle(x, (int)Math.Round(centerY - leadSize / 2f), leadSize, leadSize), color, 1f);
                    x += leadShift;
                }
                if (lines[i].Length > 0)
                    TextRenderer.DrawText(g, lines[i], font, new Point(x, y), color, flags);
                if (i != iconLine) continue;
                int textWidth = Measure(lines[i]);
                int iconX = x + textWidth + (textWidth > 0 ? space : 0);
                var bounds = new Rectangle(iconX, (int)Math.Round(centerY - iconSize / 2f), iconSize, iconSize);
                Draw(g, icon.Value, bounds, color, 1f);
            }
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
