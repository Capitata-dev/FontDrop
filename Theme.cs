using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Colors and drawing shared by the window. In a high contrast theme the system colors are used instead.
internal static class Theme
{
    static readonly bool Contrast = SystemInformation.HighContrast;
    public static readonly Color Ground = Pick(SystemColors.Control, 0xF1F6FB);
    public static readonly Color Surface = Pick(SystemColors.Window, 0xFFFFFF);
    public static readonly Color Ink = Pick(SystemColors.WindowText, 0x24262F);
    public static readonly Color Muted = Pick(SystemColors.WindowText, 0x596273);
    public static readonly Color Line = Pick(SystemColors.WindowText, 0xD5E0EB);
    public static readonly Color Outline = Pick(SystemColors.WindowText, 0x8593A5);
    public static readonly Color Selected = Pick(SystemColors.Highlight, 0xE4F1FC);
    public static readonly Color SelectedInk = Pick(SystemColors.HighlightText, 0x24262F);
    public static readonly Color Disabled = Pick(SystemColors.GrayText, 0x98A2B0);
    static readonly Color Orange = Pick(SystemColors.Highlight, 0xFF9D1C);
    static readonly Color Magenta = Pick(SystemColors.Highlight, 0xDD2AA6);
    // Darker than the logo so that white text on it stays readable.
    static readonly Color ButtonStart = Pick(SystemColors.Highlight, 0xD93B14);
    static readonly Color ButtonEnd = Pick(SystemColors.Highlight, 0xC4209A);

    public static readonly float Scale = ReadScale();
    public static readonly Image Drop = LoadImage("drop.png");
    public static readonly Image Logotype = Contrast ? null : LoadImage("logotype.png");

    static Color Pick(Color system, int rgb) { return Contrast ? system : Color.FromArgb(255, Color.FromArgb(rgb)); }

    static float ReadScale()
    {
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96F;
    }

    static Image LoadImage(string name)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            return stream == null ? null : new Bitmap(stream);
    }

    public static int Px(float value) { return (int)Math.Round(value * Scale); }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        GraphicsPath path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // The ink of the logo: orange running into magenta.
    public static LinearGradientBrush InkBrush(RectangleF r, float angle)
    {
        return new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Orange, Magenta, angle);
    }

    public static LinearGradientBrush ButtonBrush(RectangleF r, bool hover)
    {
        return new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), hover ? Darker(ButtonStart) : ButtonStart, hover ? Darker(ButtonEnd) : ButtonEnd, 0F);
    }

    static Color Darker(Color c) { return Color.FromArgb(c.R * 86 / 100, c.G * 86 / 100, c.B * 86 / 100); }

    public static void DrawCheck(Graphics g, RectangleF box, bool on, bool enabled)
    {
        using (GraphicsPath path = Round(box, 4 * Scale))
        {
            if (!on)
            {
                using (SolidBrush fill = new SolidBrush(Surface)) g.FillPath(fill, path);
                using (Pen pen = new Pen(enabled ? Outline : Disabled, Scale)) g.DrawPath(pen, path);
                return;
            }
            if (enabled) using (Brush fill = InkBrush(box, 60F)) g.FillPath(fill, path);
            else using (Brush fill = new SolidBrush(Disabled)) g.FillPath(fill, path);
            using (Pen pen = new Pen(Contrast ? SystemColors.HighlightText : Color.White, 2 * Scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[]
                {
                    new PointF(box.X + box.Width * .25F, box.Y + box.Height * .52F),
                    new PointF(box.X + box.Width * .43F, box.Y + box.Height * .70F),
                    new PointF(box.X + box.Width * .76F, box.Y + box.Height * .32F)
                });
        }
    }

    public static void DrawFocus(Graphics g, RectangleF r, float radius)
    {
        using (GraphicsPath path = Round(r, radius))
        using (Pen pen = new Pen(Ink, 1.5F * Scale)) g.DrawPath(pen, path);
    }
}

internal enum ButtonKind { Primary, Normal, Quiet }

internal sealed class RoundButton : Button
{
    readonly ButtonKind kind;
    bool hover, down;

    public RoundButton(ButtonKind kind)
    {
        this.kind = kind;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = kind == ButtonKind.Quiet ? new Padding(0) : new Padding(0, 0, 8, 0);
        Anchor = AnchorStyles.Left;
    }

    public override Size GetPreferredSize(Size proposed)
    {
        Size text = TextRenderer.MeasureText(Text, Font);
        int side = kind == ButtonKind.Primary ? 22 : kind == ButtonKind.Normal ? 14 : 8;
        return new Size(text.Width + Theme.Px(side * 2), Theme.Px(kind == ButtonKind.Primary ? 38 : kind == ButtonKind.Normal ? 34 : 28));
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (Parent != null) Parent.PerformLayout(this, "Text"); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
        float radius = 9 * Theme.Scale;
        Color ink = Theme.Ink;
        using (GraphicsPath path = Theme.Round(r, radius))
        {
            if (kind == ButtonKind.Primary)
            {
                ink = SystemInformation.HighContrast ? SystemColors.HighlightText : Color.White;
                if (Enabled) using (Brush fill = Theme.ButtonBrush(r, hover || down)) g.FillPath(fill, path);
                else using (Brush fill = new SolidBrush(Theme.Disabled)) g.FillPath(fill, path);
            }
            else if (kind == ButtonKind.Normal)
            {
                using (Brush fill = new SolidBrush(Enabled && (hover || down) ? Theme.Selected : Theme.Surface)) g.FillPath(fill, path);
                using (Pen pen = new Pen(Theme.Line, Theme.Scale)) g.DrawPath(pen, path);
                ink = !Enabled ? Theme.Disabled : hover || down ? Theme.SelectedInk : Theme.Ink;
            }
            else
            {
                if (Enabled && (hover || down)) using (Brush fill = new SolidBrush(Theme.Selected)) g.FillPath(fill, path);
                ink = !Enabled ? Theme.Disabled : hover || down ? Theme.SelectedInk : Theme.Muted;
            }
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues) Theme.DrawFocus(g, r, radius);
    }
}

internal sealed class RoundCheckBox : CheckBox
{
    public RoundCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = true;
    }

    public override Size GetPreferredSize(Size proposed)
    {
        return new Size(TextRenderer.MeasureText(Text, Font).Width + Theme.Px(30), Theme.Px(28));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float size = 17 * Theme.Scale;
        Theme.DrawCheck(g, new RectangleF(2 * Theme.Scale, (Height - size) / 2, size, size), Checked, Enabled);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(Theme.Px(25), 0, Width - Theme.Px(25), Height), Enabled ? Theme.Ink : Theme.Disabled, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues) Theme.DrawFocus(g, new RectangleF(1, 1, Width - 3, Height - 3), 6 * Theme.Scale);
    }
}

// A white panel with rounded corners. While files are dragged over the window its edge takes the ink colors.
internal class Card : Panel
{
    bool hot;

    public Card()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
    }

    public bool Hot
    {
        get { return hot; }
        set { if (hot != value) { hot = value; Invalidate(); } }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
        using (GraphicsPath path = Theme.Round(r, 14 * Theme.Scale))
        {
            using (Brush fill = new SolidBrush(BackColor)) g.FillPath(fill, path);
            if (hot) using (Brush ink = Theme.InkBrush(r, 60F)) using (Pen pen = new Pen(ink, 2 * Theme.Scale)) g.DrawPath(pen, path);
            else using (Pen pen = new Pen(Theme.Line, Theme.Scale)) g.DrawPath(pen, path);
        }
    }
}

// Shown while the list is empty.
internal sealed class DropZone : Card
{
    string title = "", detail = "";
    readonly Font titleFont;

    public DropZone(Font baseFont) { titleFont = new Font(baseFont.FontFamily, 17F, FontStyle.Bold); }

    // Bottom of the text, where the buttons go.
    public int ContentBottom { get; private set; }

    public void SetText(string newTitle, string newDetail)
    {
        title = newTitle;
        detail = newDetail;
        AccessibleName = title + " " + detail;
        PerformLayout();
        Invalidate();
    }

    int DropHeight { get { return Math.Max(0, Math.Min(Theme.Px(250), Height - Theme.Px(210))); } }
    int Top0 { get { return Math.Max(Theme.Px(16), (Height - DropHeight - Theme.Px(150)) / 2); } }

    protected override void OnLayout(LayoutEventArgs e)
    {
        ContentBottom = Top0 + DropHeight + Theme.Px(96);
        base.OnLayout(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int y = Top0, h = DropHeight;
        if (Theme.Drop != null && h > 0)
        {
            int w = h * Theme.Drop.Width / Theme.Drop.Height;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(Theme.Drop, new Rectangle((Width - w) / 2, y, w, h));
        }
        TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
        TextRenderer.DrawText(g, title, titleFont, new Rectangle(Theme.Px(16), y + h + Theme.Px(12), Width - Theme.Px(32), Theme.Px(40)), Theme.Ink, center);
        TextRenderer.DrawText(g, detail, Font, new Rectangle(Theme.Px(16), y + h + Theme.Px(52), Width - Theme.Px(32), Theme.Px(26)), Theme.Muted, center);
    }

    protected override void Dispose(bool disposing) { if (disposing) titleFont.Dispose(); base.Dispose(disposing); }
}

// A CheckedListBox with taller rows. Clicking the box checks a font; clicking its name only selects it,
// so looking through the previews does not change what will be installed.
internal sealed class FontListBox : CheckedListBox
{
    bool clickOutsideBox;

    public FontListBox()
    {
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        CheckOnClick = true;
        BackColor = Theme.Surface;
        ForeColor = Theme.Ink;
        DoubleBuffered = true;
    }

    public override int ItemHeight { get { return Theme.Px(36); } set { } }

    protected override void WndProc(ref Message m)
    {
        const int leftDown = 0x201, leftUp = 0x202, leftDouble = 0x203;
        if (m.Msg == leftDown || m.Msg == leftDouble)
            clickOutsideBox = (short)((long)m.LParam & 0xFFFF) > Theme.Px(38);
        base.WndProc(ref m);
        if (m.Msg == leftUp) clickOutsideBox = false;
    }

    protected override void OnItemCheck(ItemCheckEventArgs e)
    {
        if (clickOutsideBox) e.NewValue = e.CurrentValue;
        base.OnItemCheck(e);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;
        Graphics g = e.Graphics;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using (Brush ground = new SolidBrush(BackColor)) g.FillRectangle(ground, e.Bounds);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF row = new RectangleF(e.Bounds.X + 1, e.Bounds.Y + 1, e.Bounds.Width - 3, e.Bounds.Height - 3);
        if (selected)
            using (GraphicsPath path = Theme.Round(row, 8 * Theme.Scale))
            using (Brush fill = new SolidBrush(Theme.Selected)) g.FillPath(fill, path);
        float size = 18 * Theme.Scale;
        Theme.DrawCheck(g, new RectangleF(e.Bounds.X + 11 * Theme.Scale, e.Bounds.Y + (e.Bounds.Height - size) / 2, size, size), GetItemChecked(e.Index), Enabled);
        Rectangle text = new Rectangle(e.Bounds.X + Theme.Px(40), e.Bounds.Y, e.Bounds.Width - Theme.Px(48), e.Bounds.Height);
        TextRenderer.DrawText(g, GetItemText(Items[e.Index]), Font, text, !Enabled ? Theme.Disabled : selected ? Theme.SelectedInk : Theme.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix);
        if (selected && Focused && (e.State & DrawItemState.NoFocusRect) == 0) Theme.DrawFocus(g, row, 8 * Theme.Scale);
    }
}

// The sample text as large as fits, then the alphabet and, if the font has them, some Japanese characters.
internal sealed class FontPreview : Control
{
    const string Latin = "ABCDEFGHIJKLMNOPQRSTUVWXYZ\nabcdefghijklmnopqrstuvwxyz\n0123456789 &@?!%()";
    const string Kana = "あいうえお アイウエオ\n永東国酬愛鬱 花鳥風月";
    PrivateFontCollection fonts;
    FontFamily family;
    FontStyle style;
    bool japanese;
    string message = "";

    public FontPreview()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        TabStop = false;
    }

    public void ShowMessage(string text)
    {
        Release();
        message = text;
        AccessibleName = text;
        Invalidate();
    }

    public void ShowFont(string path)
    {
        Release();
        try
        {
            fonts = new PrivateFontCollection();
            fonts.AddFontFile(path);
            if (fonts.Families.Length == 0) throw new InvalidDataException("No font family found.");
            family = fonts.Families[0];
            style = FontStyle.Regular;
            foreach (FontStyle candidate in new[] { FontStyle.Regular, FontStyle.Bold, FontStyle.Italic, FontStyle.Bold | FontStyle.Italic })
                if (family.IsStyleAvailable(candidate)) { style = candidate; break; }
            using (Font test = new Font(family, 12F, style)) japanese = HasGlyphs(test, "あ永");
            AccessibleName = family.Name;
        }
        catch { Release(); throw; }
        Invalidate();
    }

    void Release()
    {
        if (family != null) { family.Dispose(); family = null; }
        if (fonts != null) { fonts.Dispose(); fonts = null; }
        message = "";
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void Dispose(bool disposing) { if (disposing) Release(); base.Dispose(disposing); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        Rectangle area = Rectangle.Inflate(ClientRectangle, -Theme.Px(8), -Theme.Px(6));
        if (area.Width < 20 || area.Height < 20) return;
        if (family == null)
        {
            TextRenderer.DrawText(g, message, Font, area, Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (StringFormat format = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter })
        using (Brush ink = new SolidBrush(Theme.Ink))
        using (Brush muted = new SolidBrush(Theme.Muted))
        {
            string specimen = japanese ? Latin + "\n" + Kana : Latin;
            float lower;
            using (Font small = Fit(g, specimen, format, area.Width, area.Height * .48F, 17F, 8F))
            {
                lower = g.MeasureString(specimen, small, area.Width, format).Height;
                g.DrawString(specimen, small, muted, new RectangleF(area.X, area.Bottom - lower, area.Width, lower + 2), format);
            }
            float line = area.Bottom - lower - Theme.Px(14);
            using (Pen pen = new Pen(Theme.Line, Theme.Scale)) g.DrawLine(pen, area.X, line, area.Right, line);
            float upper = line - Theme.Px(12) - area.Y;
            if (upper < Theme.Px(20) || Text.Length == 0) return;
            using (Font large = Fit(g, Text, format, area.Width, upper, 46F, 14F))
            {
                float height = Math.Min(upper, g.MeasureString(Text, large, area.Width, format).Height);
                g.DrawString(Text, large, ink, new RectangleF(area.X, area.Y + (upper - height) / 2, area.Width, height + 2), format);
            }
        }
    }

    // The largest size at which the text needs no extra line breaks, or the smallest size allowed.
    Font Fit(Graphics g, string text, StringFormat format, float width, float height, float max, float min)
    {
        using (Font probe = new Font(family, 20F, style))
        {
            SizeF size = g.MeasureString(text, probe, Int32.MaxValue, format);
            float points = 20F * Math.Min(width * .98F / Math.Max(1, size.Width), height / Math.Max(1, size.Height));
            return new Font(family, Math.Max(min, Math.Min(max, points)), style);
        }
    }

    static bool HasGlyphs(Font font, string text)
    {
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        {
            IntPtr dc = g.GetHdc(), handle = font.ToHfont(), old = SelectObject(dc, handle);
            try
            {
                ushort[] glyphs = new ushort[text.Length];
                if (GetGlyphIndices(dc, text, text.Length, glyphs, 1) == 0xFFFFFFFF) return false;
                return Array.IndexOf(glyphs, (ushort)0xFFFF) < 0;
            }
            finally
            {
                SelectObject(dc, old);
                DeleteObject(handle);
                g.ReleaseHdc(dc);
            }
        }
    }

    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr handle);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetGlyphIndicesW")] static extern uint GetGlyphIndices(IntPtr dc, string text, int count, [Out] ushort[] glyphs, uint flags);
}
