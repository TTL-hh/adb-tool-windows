namespace AdbTool.Core;

/// <summary>Tự động tìm adb.exe trên máy Windows.</summary>
public static class AdbLocator
{
    /// <summary>
    /// Tìm adb.exe theo thứ tự: đường dẫn người dùng đã chọn → PATH → vị trí cài phổ biến → gói WinGet.
    /// Trả về null nếu không tìm thấy.
    /// </summary>
    public static string? Find(string? configured = null)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var chosen = CleanPath(configured);
            if (chosen.Length > 0 && File.Exists(chosen)) return Path.GetFullPath(chosen);
        }

        foreach (var candidate in EnumerateCandidates())
        {
            try
            {
                if (File.Exists(candidate)) return Path.GetFullPath(candidate);
            }
            catch
            {
                // bỏ qua đường dẫn không hợp lệ
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateCandidates()
    {
        // 1. Trong PATH
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var entry in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var dir = CleanPath(entry);
            if (dir.Length > 0) yield return Path.Combine(dir, "adb.exe");
        }

        // 2. Vị trí cài đặt phổ biến
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        yield return Path.Combine(local, "Android", "Sdk", "platform-tools", "adb.exe");
        yield return Path.Combine(profile, "AppData", "Local", "Android", "Sdk", "platform-tools", "adb.exe");
        yield return @"C:\platform-tools\adb.exe";
        yield return @"C:\adb\adb.exe";
        yield return Path.Combine(profile, "scoop", "shims", "adb.exe");
        yield return @"C:\ProgramData\chocolatey\bin\adb.exe";

        // 3. Gói Google.PlatformTools cài bằng WinGet
        foreach (var packagesRoot in new[]
                 {
                     Path.Combine(local, "Microsoft", "WinGet", "Packages"),
                     Path.Combine(profile, "AppData", "Local", "Microsoft", "WinGet", "Packages"),
                 })
        {
            List<string> dirs;
            try
            {
                if (!Directory.Exists(packagesRoot)) continue;
                dirs = Directory.EnumerateDirectories(packagesRoot, "Google.PlatformTools*").ToList();
            }
            catch
            {
                continue;
            }

            foreach (var dir in dirs)
            {
                yield return Path.Combine(dir, "platform-tools", "adb.exe");
                List<string> nested;
                try
                {
                    nested = Directory.EnumerateFiles(dir, "adb.exe", SearchOption.AllDirectories).ToList();
                }
                catch
                {
                    nested = new List<string>();
                }
                foreach (var file in nested) yield return file;
            }
        }
    }

    private static string CleanPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        var cleaned = path.Trim().Trim('"').Trim();
        if (cleaned.Length == 0) return "";
        try
        {
            var expanded = Environment.ExpandEnvironmentVariables(cleaned);
            return expanded.TrimEnd('\\', '/');
        }
        catch
        {
            return "";
        }
    }
}
