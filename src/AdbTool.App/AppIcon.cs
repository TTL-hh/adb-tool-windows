using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AdbTool.App;

/// <summary>Tạo biểu tượng cửa sổ ngay lúc chạy (không cần tệp .ico đi kèm).</summary>
internal static class AppIcon
{
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Icon? Create()
    {
        try
        {
            using var bitmap = new Bitmap(64, 64);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (var background = new LinearGradientBrush(
                           new PointF(0, 0),
                           new PointF(64, 64),
                           Color.FromArgb(84, 158, 255),
                           Color.FromArgb(40, 92, 214)))
                using (var backgroundPath = Shape.RoundRect(new RectangleF(2, 2, 60, 60), 14f))
                {
                    g.FillPath(background, backgroundPath);
                }

                // Điện thoại cách điệu
                using (var body = new SolidBrush(Color.White))
                using (var bodyPath = Shape.RoundRect(new RectangleF(21, 11, 22, 42), 5f))
                {
                    g.FillPath(body, bodyPath);
                }
                using (var screen = new SolidBrush(Color.FromArgb(44, 104, 222)))
                using (var screenPath = Shape.RoundRect(new RectangleF(24.5f, 16, 15, 28), 2f))
                {
                    g.FillPath(screen, screenPath);
                }
                using (var dot = new SolidBrush(Color.White))
                {
                    g.FillEllipse(dot, 29.5f, 46.5f, 5, 5);
                }

                // Tia kết nối nhỏ bên phải điện thoại
                using var link = new Pen(Color.FromArgb(230, 255, 255, 255), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(link, 36.5f, 22f, 16f, 16f, -60f, 120f);
                g.DrawArc(link, 36.5f, 30f, 22f, 22f, -55f, 110f);
            }

            var handle = bitmap.GetHicon();
            try
            {
                using var temporary = Icon.FromHandle(handle);
                return (Icon)temporary.Clone();
            }
            finally
            {
                DestroyIcon(handle);
            }
        }
        catch
        {
            return null;
        }
    }
}
