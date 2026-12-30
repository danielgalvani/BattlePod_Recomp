using System.Drawing;

// Cores comuns às janelas do Battle Pod.
static class Theme
{
    public static readonly Color Background = Color.FromArgb(12, 14, 20);
    public static readonly Color Accent = Color.FromArgb(255, 214, 64);
    public static readonly Color Panel = Color.FromArgb(44, 49, 62);
    public static readonly Color Muted = Color.FromArgb(176, 182, 196);

    // Versão do programa, no canto de cima das janelas. O número fica em App.csproj.
    public static readonly string Version = "v" + Number(typeof(Theme).Assembly.GetName().Version!);

    static string Number(Version version) => version.ToString(version.Revision > 0 ? 4 : 3);

    public static void DrawVersion(System.Drawing.Graphics g, float scale)
    {
        using var font = Font(17 * scale, strong: false);
        using var brush = new SolidBrush(Muted);
        g.DrawString(Version, font, brush, 20 * scale, 18 * scale);
    }

    public static Font Font(float pixels, bool strong = true) =>
        new(strong ? "Segoe UI Semibold" : "Segoe UI", pixels, GraphicsUnit.Pixel);
}