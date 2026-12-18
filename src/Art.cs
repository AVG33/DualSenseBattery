using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

static class Art
{
    public const int W = 396, H = 320;
    static Color Ink
    {
        get
        {
            return AppTheme.Ink;
        }
    }
    static Color Blue
    {
        get
        {
            return AppTheme.Accent;
        }
    }
    static Color Green
    {
        get
        {
            return AppTheme.Green;
        }
    }
    static Color Muted
    {
        get
        {
            return AppTheme.Muted;
        }
    }
    static Color Gray
    {
        get
        {
            return AppTheme.Line;
        }
    }
    static Color Paper
    {
        get
        {
            return AppTheme.Paper;
        }
    }
    static Color Red
    {
        get
        {
            return AppTheme.Red;
        }
    }
    static Color Accent(Reading r)
    {
        return r.Charging || r.Percent == 100 ? Green : r.Low || r.Raw >= 160 ? Red : r.Percent < 0 ? Muted : Blue;
    }
    public static GraphicsPath Box(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    static void Fill(Graphics g, Color c, float x, float y, float w, float h, float radius)
    {
        using (var path = Box(x, y, w, h, radius))
        using (var b = new SolidBrush(c))
            g.FillPath(b, path);
    }
    static void Dot(Graphics g, Color c, float x, float y, float radius)
    {
        using (var b = new SolidBrush(c))
            g.FillEllipse(b, x - radius, y - radius, radius * 2, radius * 2);
    }
    static void Label(Graphics g, string s, float x, float y, float size, Color c, bool bold = false, bool center = false)
    {
        using (var f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
        using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            fmt.LineAlignment = StringAlignment.Center;
            if (center)
                fmt.Alignment = StringAlignment.Center;
            g.DrawString(s, f, b, new PointF(x, y), fmt);
        }
    }
    public static void Controller(Graphics g, bool active)
    {
        var restore = g.Save();
        g.TranslateTransform(218, 71);
        g.ScaleTransform(0.94f, 0.94f);
        Color dark = Color.FromArgb(31, 40, 59), edge = Color.FromArgb(167, 181, 203);
        using (var shadow = new SolidBrush(Color.FromArgb(12, 61, 83, 142)))
        {
            for (int i = 0; i < 6; i++)
                g.FillEllipse(shadow, 6 + i * 2, 76 + i, 154 - 4 * i, 16 - i);
        }
        Fill(g, dark, 23, 1, 29, 14, 6);
        Fill(g, dark, 114, 1, 29, 14, 6);
        using (var shell = new GraphicsPath())
        {
            shell.AddBezier(3, 76, 6, 49, 13, 9, 32, 7);
            shell.AddBezier(32, 7, 52, 4, 114, 4, 134, 7);
            shell.AddBezier(134, 7, 153, 9, 160, 49, 163, 76);
            shell.AddBezier(163, 76, 166, 100, 150, 92, 139, 79);
            shell.AddLine(139, 79, 122, 61);
            shell.AddLine(122, 61, 44, 61);
            shell.AddLine(44, 61, 27, 79);
            shell.AddBezier(27, 79, 16, 92, 0, 100, 3, 76);
            shell.CloseFigure();
            using (var grad = new LinearGradientBrush(new Point(0, 8), new Point(0, 90), Color.White, Color.FromArgb(210, 219, 237)))
            using (var pen = new Pen(edge, 1.3f))
            {
                g.FillPath(grad, shell);
                g.DrawPath(pen, shell);
            }
        }
        using (var p = new GraphicsPath())
        {
            p.AddBezier(13, 89, 27, 71, 25, 48, 48, 43);
            p.AddLine(48, 43, 118, 43);
            p.AddBezier(118, 43, 141, 48, 139, 71, 153, 89);
            p.AddBezier(153, 89, 142, 85, 134, 68, 118, 67);
            p.AddLine(118, 67, 48, 67);
            p.AddBezier(48, 67, 32, 68, 24, 85, 13, 89);
            using (var b = new SolidBrush(dark))
                g.FillPath(b, p);
        }
        using (var pad = new GraphicsPath())
        {
            pad.AddBezier(49, 10, 49, 6, 117, 6, 117, 10);
            pad.AddBezier(117, 10, 117, 15, 111, 39, 106, 39);
            pad.AddLine(106, 39, 60, 39);
            pad.AddBezier(60, 39, 55, 39, 49, 15, 49, 10);
            using (var b = new LinearGradientBrush(new Point(0, 8), new Point(0, 39), Color.White, Color.FromArgb(226, 232, 241)))
            using (var pen = new Pen(active ? Color.FromArgb(42, 94, 229) : edge, 2.4f))
            {
                g.FillPath(b, pad);
                g.DrawPath(pen, pad);
            }
        }
        for (int i = 0; i < 2; i++)
        {
            int sx = i == 0 ? 55 : 111;
            Dot(g, dark, sx, 55, 15);
            Dot(g, Color.FromArgb(91, 106, 131), sx, 55, 11);
            Dot(g, Color.FromArgb(21, 32, 55), sx, 55, 10);
            Dot(g, Color.FromArgb(61, 73, 93), sx, 55, 8);
            Fill(g, Color.FromArgb(91, 106, 131), i == 0 ? 42 : 120, 14, 4, 8, 2);
        }
        for (int j = 0; j < 3; j++)
            for (int k = 0; k < 5 - j; k++)
                Dot(g, Color.FromArgb(91, 106, 131), 75 + k * 4 + j * 2, 42 + j * 3, 0.85f);
        Fill(g, Color.FromArgb(226, 232, 241), 79, 58, 8, 2, 1);
        for (int i = 0; i < 4; i++)
        {
            var save = g.Save();
            g.TranslateTransform(33, 34);
            g.RotateTransform(90 * i);
            Fill(g, edge, -4.5f, -13, 9, 11, 2);
            Fill(g, Color.FromArgb(244, 247, 252), -3.5f, -12, 7, 9, 2);
            using (var b = new SolidBrush(Color.FromArgb(91, 106, 131)))
                g.FillPolygon(b, new Point[] { new Point(-2, -8), new Point(0, -11), new Point(2, -8) });
            g.Restore(save);
        }
        int[] xs = { 133, 145, 133, 121 }, ys = { 22, 34, 46, 34 };
        for (int i = 0; i < 4; i++)
        {
            Dot(g, edge, xs[i], ys[i], 6.3f);
            Dot(g, Color.White, xs[i], ys[i], 5.4f);
        }
        using (var pen = new Pen(Color.FromArgb(91, 106, 131), 1.1f))
        {
            g.DrawPolygon(pen, new Point[] { new Point(133, 19), new Point(136, 24), new Point(130, 24) });
            g.DrawEllipse(pen, 142, 31, 6, 6);
            g.DrawLine(pen, 131, 44, 135, 48);
            g.DrawLine(pen, 135, 44, 131, 48);
            g.DrawRectangle(pen, 118.5f, 31.5f, 5, 5);
        }
        g.Restore(restore);
    }
    static void Switch(Graphics g, float y, string title, bool on, bool hover)
    {
        Fill(g, on ? (hover ? (AppTheme.Dark ? Color.White : Color.FromArgb(26, 79, 148)) : Blue) : hover ? Muted : AppTheme.ToggleOff, 24, y - 9.5f, 34, 19, 9.5f);
        Dot(g, on ? AppTheme.OnAccent : Color.White, on ? 48.5f : 33.5f, y, 7);
        Label(g, title, 69, y, 14, hover || on ? Ink : Muted);
    }
    public static void Paint(Graphics g, Reading r, bool startup, int hover, bool pin = true, bool minimize = true, bool failed = false)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Paper);
        Color accent = Accent(r);
        Label(g, "DualSense", 24, 28, 19, Ink, true);
        if (r.Link != "")
        {
            int w = r.Link == "USB" ? 64 : 96;
            Fill(g, AppTheme.Tint, 132, 16, w, 25, 12);
            Dot(g, Blue, 146, 28.5f, 3.5f);
            Label(g, r.Link, 156, 28, 13, Blue, true);
        }
        if (hover == 8)
            Fill(g, Gray, 303, 10, 36, 36, 10);
        AppTheme.Symbol(g, 321, 28, hover == 8 ? Blue : Muted);
        if (hover == 1)
            Fill(g, Gray, 343, 10, 36, 36, 10);
        using (var pen = new Pen(Muted, 1.8f))
        {
            g.DrawLine(pen, 356, 23, 366, 33);
            g.DrawLine(pen, 366, 23, 356, 33);
        }
        if (r.Percent >= 0)
        {
            string digits = r.Percent.ToString();
            Label(g, digits, 21, 92, 64, Ink, true);
            Label(g, "%", digits.Length == 3 ? 133 : digits.Length == 2 ? 100 : 64, 102, 32, Muted, true);
        }
        else
            Label(g, "—", 24, 90, 54, Muted, true);
        if (r.Charging)
        {
            using (var b = new SolidBrush(accent))
                g.FillPolygon(b, new Point[] { new Point(34, 130), new Point(25, 142), new Point(31, 142), new Point(29, 151), new Point(40, 138), new Point(33, 138) });
        }
        else
            Dot(g, accent, 31, 141, 5);
        Label(g, r.Status, 46, 140, r.Status.Length > 19 ? 13 : 15, accent, true);
        Controller(g, r.Link != "");
        Fill(g, Gray, 24, 172, 348, 10, 5);
        if (r.Percent > 0)
            Fill(g, accent, 24, 172, 3.48f * r.Percent, 10, 5);
        using (var pen = new Pen(Gray))
            g.DrawLine(pen, 24, 201, 372, 201);
        Switch(g, 224.5f, "Показывать возле часов", pin, hover == 4);
        Switch(g, 259.5f, "Запускать свёрнутой", minimize, hover == 5);
        Switch(g, 294.5f, "Запуск с Windows", startup, hover == 2);
        if (failed)
            Label(g, "Настроить…", 291, 224, 13, hover == 6 ? Ink : Blue, true);
        Label(g, "Выйти", 331, 294, 14, hover == 3 ? Red : Muted, true);
        using (var border = Box(0.5f, 0.5f, W - 1, H - 1, 15))
        using (var pen = new Pen(Gray))
            g.DrawPath(pen, border);
    }
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    static void MiniPad(Graphics g, Color ink, float x, float y, float width)
    {
        var saved = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(width / 20f, width / 20f);
        using (var path = new GraphicsPath(FillMode.Alternate))
        using (var brush = new SolidBrush(ink))
        {
            path.AddBezier(0, 10, 0.2f, 6, 1.3f, 0, 5, 0);
            path.AddBezier(5, 0, 8, 0, 12, 0, 15, 0);
            path.AddBezier(15, 0, 18.7f, 0, 19.8f, 6, 20, 10);
            path.AddBezier(20, 10, 20, 14, 16.9f, 13.4f, 14, 9.5f);
            path.AddLine(14, 9.5f, 6, 9.5f);
            path.AddBezier(6, 9.5f, 3.1f, 13.4f, 0, 14, 0, 10);
            path.CloseFigure();
            path.AddPolygon(new PointF[]{
                new PointF(4.5f,2),new PointF(6,2),new PointF(6,4),new PointF(8,4),
                new PointF(8,5.5f),new PointF(6,5.5f),new PointF(6,7.5f),new PointF(4.5f,7.5f),
                new PointF(4.5f,5.5f),new PointF(2.5f,5.5f),new PointF(2.5f,4),new PointF(4.5f,4)});
            path.AddEllipse(12, 4.7f, 2.4f, 2.4f);
            path.AddEllipse(14.7f, 2.3f, 2.4f, 2.4f);
            g.FillPath(brush, path);
        }
        g.Restore(saved);
    }
    static void Numerals(Graphics g, Color ink, int percent, int size, int height, int top)
    {
        string text = percent.ToString();
        using (var family = new FontFamily("Segoe UI"))
        using (var path = new GraphicsPath())
        using (var b = new SolidBrush(ink))
        {
            path.AddString(text, family, (int)FontStyle.Bold, 128, Point.Empty, StringFormat.GenericTypographic);
            var bounds = path.GetBounds();
            float w = text.Length == 1 ? (float)Math.Round(size * .43f) : size - (text.Length == 3 ? 0 : 2);
            float h = text.Length == 3 ? height - 1 : height;
            using (var m = new Matrix(w / bounds.Width, 0, 0, h / bounds.Height,
                (size - w) * .5f - bounds.Left * w / bounds.Width, top + height - h - bounds.Top * h / bounds.Height))
            {
                path.Transform(m);
                g.FillPath(b, path);
            }
        }
    }
    public static Icon Badge(Reading r, int size, bool light = false, bool pad = false)
    {
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Color fg = light ? Color.FromArgb(31, 35, 43) : Color.White;
            Color active = r.Low || r.Raw >= 160 ? (light ? Color.FromArgb(190, 55, 62) : Color.FromArgb(255, 102, 97))
                : r.Charging || r.Percent == 100 ? (light ? Color.FromArgb(0, 130, 95) : Color.FromArgb(68, 230, 151))
                : light ? Color.FromArgb(42, 94, 229) : Color.FromArgb(86, 176, 255);
            if (r.Percent < 0)
            {
                MiniPad(g, r.Raw >= 160 ? active : Color.FromArgb(165, fg), 0, size * .18f, size);
            }
            else
            {
                int inset = Math.Max(1, size / 16), bar = Math.Max(2, (int)Math.Round(size * .105)),
                    gap = Math.Max(2, (int)Math.Round(size * .12)), width = size - 2 * inset;
                int y = size - inset - bar, height = y - inset - gap;
                Color ink = r.Low || r.Charging ? active : fg;
                if (pad)
                    MiniPad(g, ink, 0, (y - gap - size * .64f) / 2f, size);
                else
                    Numerals(g, ink, r.Percent, size, height, inset);
                Fill(g, light ? Color.FromArgb(181, 189, 201) : Color.FromArgb(94, 103, 116), inset, y, width, bar, bar * .5f);
                Fill(g, active, inset, y, Math.Max(bar, (int)Math.Round(width * r.Percent / 100f)), bar, bar * .5f);
            }
            IntPtr h = bmp.GetHicon();
            try
            {
                return (Icon)Icon.FromHandle(h).Clone();
            }
            finally { DestroyIcon(h); }
        }
    }
}
