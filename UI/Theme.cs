using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace DuoCastColors.UI;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(0x12, 0x13, 0x17);
    public static readonly Color Card = Color.FromArgb(0x1B, 0x1D, 0x23);
    public static readonly Color CardHover = Color.FromArgb(0x23, 0x26, 0x2E);
    public static readonly Color Track = Color.FromArgb(0x2C, 0x30, 0x3A);
    public static readonly Color Border = Color.FromArgb(0x2E, 0x32, 0x3C);
    public static readonly Color Text = Color.FromArgb(0xE8, 0xEA, 0xF0);
    public static readonly Color TextDim = Color.FromArgb(0x9A, 0xA0, 0xAD);
    public static readonly Color Ok = Color.FromArgb(0x4A, 0xDE, 0x80);
    public static readonly Color Warn = Color.FromArgb(0xFB, 0xBF, 0x24);
    public static readonly Color Bad = Color.FromArgb(0xF8, 0x71, 0x71);
    public static readonly Color DefaultAccent = Color.FromArgb(0x8B, 0x7C, 0xFF);

    public const string FontName = "Segoe UI";
    public static Font Regular(float pt) => new(FontName, pt, FontStyle.Regular);
    public static Font Semibold(float pt) => new("Segoe UI Semibold", pt, FontStyle.Regular);

    /// <summary>An accent that stays visible on the dark background.</summary>
    public static Color AccentFrom(Color c)
    {
        double lum = (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;
        if (lum < 0.08) return DefaultAccent;
        return c;
    }

    public static Color TextOn(Color c) =>
        (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255 > 0.55 ? Color.FromArgb(0x10, 0x10, 0x14) : Color.White;

    public static Color Blend(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static Color WithAlpha(Color c, int alpha) => Color.FromArgb(Math.Clamp(alpha, 0, 255), c.R, c.G, c.B);

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Dark title bar (Windows 10 2004+) and matching caption color (Windows 11).</summary>
    public static void ApplyDarkTitleBar(Form form)
    {
        int on = 1;
        DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int));
        int caption = Background.R | (Background.G << 8) | (Background.B << 16);
        DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
    }

    public static ToolStripRenderer MenuRenderer { get; } = new ToolStripProfessionalRenderer(new MenuColors());

    private sealed class MenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Card;
        public override Color MenuBorder => Border;
        public override Color MenuItemBorder => Border;
        public override Color MenuItemSelected => CardHover;
        public override Color ImageMarginGradientBegin => Card;
        public override Color ImageMarginGradientMiddle => Card;
        public override Color ImageMarginGradientEnd => Card;
    }
}

/// <summary>Base for the owner-drawn controls: double-buffered, painted on the parent's background.</summary>
internal abstract class DarkControl : Control
{
    protected DarkControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
    }

    protected float S => DeviceDpi / 96f;

    protected static Graphics Prepare(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        return e.Graphics;
    }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}
