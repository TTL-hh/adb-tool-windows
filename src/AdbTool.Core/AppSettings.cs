using System.Text.Json;

namespace AdbTool.Core;

/// <summary>Thiết lập được lưu trong %APPDATA%\AdbTool\settings.json.</summary>
public sealed class AppSettings
{
    public string? AdbPath { get; set; }
    public string ScreenshotFolder { get; set; } = DefaultScreenshotFolder;
    public bool OpenScreenshotAfterCapture { get; set; } = true;
    public string LastPairHost { get; set; } = "";
    public string LastPairPort { get; set; } = "";
    public string LastConnectEndpoint { get; set; } = "";
    public string LastPushFolder { get; set; } = "/sdcard/Download";
    public string LastPullRemote { get; set; } = "/sdcard/Download/";
    public string LastPullLocal { get; set; } = "";
    public string LastInstallFolder { get; set; } = "";

    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AdbTool");

    public static string DefaultScreenshotFolder
    {
        get
        {
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrWhiteSpace(pictures))
                pictures = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
            return Path.Combine(pictures, "AdbTool");
        }
    }

    public static string DefaultPath => Path.Combine(DefaultDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Đọc thiết lập; nếu tệp không tồn tại hoặc hỏng thì trả về mặc định.</summary>
    public static AppSettings Load(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            if (!File.Exists(path)) return new AppSettings();
            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            return loaded is null ? new AppSettings() : Normalize(loaded);
        }
        catch
        {
            return new AppSettings();
        }
    }

    /// <summary>Lưu thiết lập (ghi ra tệp tạm rồi thay thế để tránh hỏng tệp).</summary>
    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(this, JsonOptions);
        var temp = path + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Lưu thiết lập, trả về false nếu lỗi ghi tệp.</summary>
    public bool TrySave(string? path = null)
    {
        try
        {
            Save(path);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static AppSettings Normalize(AppSettings s)
    {
        s.ScreenshotFolder = string.IsNullOrWhiteSpace(s.ScreenshotFolder) ? DefaultScreenshotFolder : s.ScreenshotFolder;
        s.LastPairHost ??= "";
        s.LastPairPort ??= "";
        s.LastConnectEndpoint ??= "";
        s.LastPushFolder = string.IsNullOrWhiteSpace(s.LastPushFolder) ? "/sdcard/Download" : s.LastPushFolder;
        s.LastPullRemote = string.IsNullOrWhiteSpace(s.LastPullRemote) ? "/sdcard/Download/" : s.LastPullRemote;
        s.LastPullLocal ??= "";
        s.LastInstallFolder ??= "";
        return s;
    }
}
