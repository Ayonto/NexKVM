using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexKVM;

/// <summary>Colours, fonts and drawing helpers shared by the whole UI.</summary>
internal static class Theme
{
    public static readonly Color Bg = Hex(0xF3EFE6);
    public static readonly Color Surface = Hex(0xFCFAF5);
    public static readonly Color Field = Color.White;
    public static readonly Color Border = Hex(0xC8C4B9);
    public static readonly Color BorderStrong = Hex(0x787C82);
    public static readonly Color Text = Hex(0x0F1115);
    public static readonly Color Muted = Hex(0x535962);
    public static readonly Color OnDark = Hex(0xE7EAF0);
    public static readonly Color MutedOnDark = Hex(0xB0B8C6);
    public static readonly Color Accent = Hex(0x4F8CFF);
    public static readonly Color AccentHover = Hex(0x73A4FF);
    public static readonly Color AccentDown = Hex(0x4382F0);
    public static readonly Color Focus = Hex(0x245DBD);
    public static readonly Color Diagram = Hex(0xDEE7F6);
    public static readonly Color Grid = Hex(0xC1CDDE);
    public static readonly Color Guide = Hex(0x8798B0);
    public static readonly Color Success = Hex(0x72DAB1);
    public static readonly Color Warning = Hex(0xF5C576);
    public static readonly Color Danger = Hex(0xA83041);
    public static readonly Color DangerHover = Hex(0xBE3C4F);
    public static readonly Color DangerDown = Hex(0x902638);

    public static readonly Bitmap BrandMark = new(typeof(Theme), "icon.png");

    // GDI+ needs the font data for the lifetime of the private collection.
    private static readonly List<byte[]> FontData = new();
    private static readonly PrivateFontCollection Typeface = new();
    private static readonly FontFamily Mono = LoadMono();
    public static readonly Font Body = new(Mono, 9.75f);
    public static readonly Font Small = new(Mono, 9f);
    public static readonly Font Strong = new(Mono, 9.75f, FontStyle.Bold);
    public static readonly Font CardTitle = new(Mono, 11f, FontStyle.Bold);
    public static readonly Font Brand = new(Mono, 20f, FontStyle.Bold);
    public static readonly Font ButtonFont = new(Mono, 10.5f, FontStyle.Bold);

    private static FontFamily LoadMono()
    {
        foreach (string face in new[] { "IBMPlexMono-Regular.ttf", "IBMPlexMono-Bold.ttf" })
        {
            using var stream = typeof(Theme).Assembly.GetManifestResourceStream(face)
                ?? throw new InvalidOperationException($"Missing embedded typeface {face}.");
            var data = GC.AllocateArray<byte>(checked((int)stream.Length), pinned: true);
            stream.ReadExactly(data);
            FontData.Add(data);
            var address = Marshal.UnsafeAddrOfPinnedArrayElement(data, 0);

            // Native edit controls and TextRenderer use GDI. Register the same faces there,
            // privately for this process, so Windows does not substitute an installed font.
            AddFontMemResourceEx(address, (uint)data.Length, IntPtr.Zero, out _);
            Typeface.AddMemoryFont(address, data.Length);
        }
        return Typeface.Families[0];
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr AddFontMemResourceEx(IntPtr data, uint size, IntPtr reserved, out uint count);

    private static Color Hex(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));

    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, RectangleF r, float radius, Color fill, Color? border = null, float borderWidth = 1f)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        if (border.HasValue) r = RectangleF.Inflate(r, -borderWidth / 2, -borderWidth / 2);
        using var path = RoundRect(r, radius);
        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        if (border.HasValue)
        {
            using var pen = new Pen(border.Value, borderWidth);
            g.DrawPath(pen, path);
        }
    }

    /// <summary>Match the native title bar to the graphite header.</summary>
    public static void ApplyWindowChrome(Form f)
    {
        int on = 1, caption = ColorRef(Text), text = ColorRef(OnDark), border = ColorRef(Text);
        Native.DwmSetWindowAttribute(f.Handle, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, 4);
        Native.DwmSetWindowAttribute(f.Handle, Native.DWMWA_CAPTION_COLOR, ref caption, 4);
        Native.DwmSetWindowAttribute(f.Handle, Native.DWMWA_TEXT_COLOR, ref text, 4);
        Native.DwmSetWindowAttribute(f.Handle, Native.DWMWA_BORDER_COLOR, ref border, 4);
    }

    private static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);
}
