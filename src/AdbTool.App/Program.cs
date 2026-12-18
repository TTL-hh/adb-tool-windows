using System.Text;

namespace AdbTool.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Ghi lại lỗi không xử lý được vào %APPDATA%\AdbTool\crash.log để tiện chẩn đoán
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportCrash(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportCrash(e.ExceptionObject as Exception);

        ApplicationConfiguration.Initialize();
        var pageKey = args.FirstOrDefault(a => a.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))?["--page=".Length..];
        Application.Run(new MainForm(pageKey));
    }

    private static void ReportCrash(Exception? ex)
    {
        if (ex is null) return;
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AdbTool");
            Directory.CreateDirectory(folder);
            var logPath = Path.Combine(folder, "crash.log");
            var builder = new StringBuilder();
            builder.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().Name}: {ex.Message}");
            builder.AppendLine(ex.ToString());
            builder.AppendLine();
            File.AppendAllText(logPath, builder.ToString(), Encoding.UTF8);
        }
        catch
        {
            // Không ghi được log thì thôi, vẫn hiển thị hộp thoại bên dưới
        }

        try
        {
            MessageBox.Show(
                "ADB Tool gặp lỗi không mong muốn:\n\n" + ex.Message +
                "\n\nChi tiết đã được ghi vào %APPDATA%\\AdbTool\\crash.log",
                "ADB Tool — Lỗi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
            // Bỏ qua nếu không hiển thị được hộp thoại
        }
    }
}
