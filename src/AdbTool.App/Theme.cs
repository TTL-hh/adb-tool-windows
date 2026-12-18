using System.Drawing;

namespace AdbTool.App;

/// <summary>Bảng màu và font dùng chung cho giao diện tối.</summary>
internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(15, 18, 24);
    public static readonly Color Sidebar = Color.FromArgb(17, 21, 29);
    public static readonly Color Card = Color.FromArgb(24, 29, 39);
    public static readonly Color Input = Color.FromArgb(13, 17, 24);
    public static readonly Color Console = Color.FromArgb(10, 13, 19);
    public static readonly Color Border = Color.FromArgb(45, 56, 76);
    public static readonly Color BorderSoft = Color.FromArgb(34, 43, 59);
    public static readonly Color Text = Color.FromArgb(233, 237, 245);
    public static readonly Color Muted = Color.FromArgb(140, 153, 175);
    public static readonly Color Accent = Color.FromArgb(64, 140, 255);
    public static readonly Color AccentSoft = Color.FromArgb(28, 46, 78);
    public static readonly Color Success = Color.FromArgb(52, 211, 153);
    public static readonly Color Warning = Color.FromArgb(251, 191, 36);
    public static readonly Color Danger = Color.FromArgb(248, 113, 113);
    public static readonly Color DangerSoft = Color.FromArgb(58, 30, 36);

    public static readonly Font Base = new("Segoe UI", 9.75f);
    public static readonly Font Small = new("Segoe UI", 8.75f);
    public static readonly Font SmallBold = new("Segoe UI", 8.75f, FontStyle.Bold);
    public static readonly Font Bold = new("Segoe UI", 9.75f, FontStyle.Bold);
    public static readonly Font CardTitle = new("Segoe UI", 12f, FontStyle.Bold);
    public static readonly Font Big = new("Segoe UI", 15f, FontStyle.Bold);
    public static readonly Font PageTitle = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font AppTitle = new("Segoe UI", 15f, FontStyle.Bold);
    public static readonly Font Hero = new("Segoe UI", 20f, FontStyle.Bold);
    public static readonly Font Nav = new("Segoe UI", 10f);
    public static readonly Font NavActive = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Mono = new("Consolas", 10f);
    public static readonly Font MonoSmall = new("Consolas", 9f);
}

internal enum ButtonStyle
{
    Primary,
    Secondary,
    Danger,
}
