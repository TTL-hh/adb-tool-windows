using System.Globalization;
using System.Text.RegularExpressions;

namespace AdbTool.Core;

/// <summary>Các hàm thuần (không gọi adb) để phân tích output và kiểm tra dữ liệu nhập.</summary>
public static class AdbParsers
{
    /// <summary>Phân tích output của `adb devices -l`.</summary>
    public static List<AdbDevice> ParseDevices(string? output)
    {
        var list = new List<AdbDevice>();
        if (string.IsNullOrWhiteSpace(output)) return list;

        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("*", StringComparison.Ordinal) ||
                line.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("adb server", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("adb: ", StringComparison.OrdinalIgnoreCase))
                continue;

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            var serial = parts[0];
            string state;
            int restStart;
            if (parts.Length >= 3 && parts[1] == "no" && parts[2] == "permissions")
            {
                state = "no permissions";
                restStart = 3;
            }
            else
            {
                state = parts[1];
                restStart = 2;
            }

            string? model = null, product = null, device = null, transportId = null;
            for (var i = restStart; i < parts.Length; i++)
            {
                var token = parts[i];
                var colon = token.IndexOf(':');
                if (colon <= 0) continue;
                var key = token[..colon];
                var value = token[(colon + 1)..];
                switch (key)
                {
                    case "model": model = value.Replace('_', ' '); break;
                    case "product": product = value; break;
                    case "device": device = value; break;
                    case "transport_id": transportId = value; break;
                }
            }

            list.Add(new AdbDevice(serial, state, model, product, device, transportId));
        }

        return list;
    }

    /// <summary>Nhãn tiếng Việt cho trạng thái thiết bị của adb.</summary>
    public static string DescribeState(string? state) => state switch
    {
        "device" => "Trực tuyến",
        "offline" => "Ngoại tuyến",
        "unauthorized" => "Chưa cấp quyền USB",
        "authorizing" => "Đang chờ cấp quyền",
        "connecting" => "Đang kết nối",
        "recovery" => "Recovery",
        "sideload" => "Sideload",
        "bootloader" => "Bootloader",
        "no permissions" => "Thiếu quyền truy cập USB",
        _ => string.IsNullOrWhiteSpace(state) ? "Không rõ" : state!,
    };

    /// <summary>Phân tích output của `adb shell getprop` dạng `[key]: [value]`.</summary>
    public static Dictionary<string, string> ParseGetProp(string? output)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(output)) return dict;

        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith('[')) continue;
            var sep = line.IndexOf("]: [", StringComparison.Ordinal);
            if (sep < 0) continue;
            var key = line[1..sep];
            var valueStart = sep + 4;
            var valueEnd = line.LastIndexOf(']');
            if (key.Length == 0 || valueEnd < valueStart) continue;
            dict[key] = line[valueStart..valueEnd];
        }

        return dict;
    }

    /// <summary>Phân tích output của `adb shell dumpsys battery`.</summary>
    public static BatteryInfo ParseBattery(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return new BatteryInfo(null, null, null);

        int? level = null;
        int? status = null;
        double? tempC = null;
        var powered = false;

        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            var line = raw.Trim();
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            switch (key)
            {
                case "level":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l)) level = l;
                    break;
                case "status":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s)) status = s;
                    break;
                case "temperature":
                    if (double.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var t)) tempC = t / 10.0;
                    break;
                case "ac powered":
                case "usb powered":
                case "wireless powered":
                    if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)) powered = true;
                    break;
            }
        }

        // status: 2 = đang sạc, 5 = đầy pin; 3 = đang xả, 4 = không sạc.
        bool? charging = status.HasValue ? status is 2 or 5 : powered ? true : null;
        return new BatteryInfo(level, charging, tempC);
    }

    /// <summary>Phân tích output của `adb shell df -k /data` (đơn vị KB).</summary>
    public static StorageInfo? ParseDf(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return null;
        var lines = output.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 2) return null;

        for (var i = lines.Length - 1; i >= 1; i--)
        {
            var parts = lines[i].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            for (var j = 0; j + 3 < parts.Length; j++)
            {
                if (long.TryParse(parts[j], NumberStyles.Integer, CultureInfo.InvariantCulture, out var total) &&
                    long.TryParse(parts[j + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var used) &&
                    long.TryParse(parts[j + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var avail) &&
                    parts[j + 3].EndsWith('%'))
                {
                    if (total <= 0) continue;
                    return new StorageInfo(used, total, avail);
                }
            }
        }

        return null;
    }

    /// <summary>Phân tích `adb shell wm size`: ưu tiên Override size nếu có, sau đó Physical size.</summary>
    public static string ParseWmSize(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return "";
        string? physical = null, over = null;
        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            var m = Regex.Match(raw.Trim(), @"^(Physical|Override) size:\s*(\d+x\d+)", RegexOptions.IgnoreCase);
            if (!m.Success) continue;
            if (m.Groups[1].Value.Equals("Physical", StringComparison.OrdinalIgnoreCase)) physical = m.Groups[2].Value;
            else over = m.Groups[2].Value;
        }
        return over ?? physical ?? "";
    }

    /// <summary>Lấy IPv4 Wi-Fi từ output của `ip -f inet addr show wlan0` (bỏ qua loopback).</summary>
    public static string ParseWifiIp(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return "";
        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            // Android cũ: "inet addr:192.168.1.5  Bcast:..." — mới: "inet 192.168.1.5/24 brd ..."
            var m = Regex.Match(raw.Trim(), @"^inet\s+(?:addr:)?(\d{1,3}(?:\.\d{1,3}){3})");
            if (!m.Success) continue;
            var ip = m.Groups[1].Value;
            if (ip.StartsWith("127.", StringComparison.Ordinal)) continue;
            return ip;
        }
        return "";
    }

    /// <summary>
    /// Lấy IPv4 Wi-Fi từ output của `ip route` dạng "... dev wlan0 ... src 192.168.1.5 ...".
    /// Dùng làm phương án dự phòng khi không đọc được `ip addr show wlan0`.
    /// </summary>
    public static string ParseWifiIpFromRoute(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return "";
        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var m = Regex.Match(line, @"\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})");
            if (!m.Success) continue;
            var ip = m.Groups[1].Value;
            if (ip.StartsWith("127.", StringComparison.Ordinal)) continue;
            // ưu tiên tuyến có dev wlan0 nếu output có nhiều dòng
            if (line.Contains("dev wlan0", StringComparison.Ordinal)) return ip;
        }
        var fallback = Regex.Match(output, @"\bsrc\s+(\d{1,3}(?:\.\d{1,3}){3})");
        return fallback.Success && !fallback.Groups[1].Value.StartsWith("127.", StringComparison.Ordinal) ? fallback.Groups[1].Value : "";
    }

    /// <summary>Tổng hợp các output thành DeviceDetails.</summary>
    public static DeviceDetails BuildDetails(
        IReadOnlyDictionary<string, string> props,
        string? batteryOutput,
        string? dfOutput,
        string? wmSizeOutput,
        string? wifiIpOutput)
    {
        string Get(params string[] keys)
        {
            foreach (var key in keys)
                if (props.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            return "";
        }

        var battery = ParseBattery(batteryOutput);
        var storage = ParseDf(dfOutput);

        return new DeviceDetails
        {
            Manufacturer = Get("ro.product.manufacturer"),
            Model = Get("ro.product.model", "ro.product.vendor.model"),
            AndroidVersion = Get("ro.build.version.release"),
            Sdk = Get("ro.build.version.sdk"),
            Abi = Get("ro.product.cpu.abi"),
            Serial = Get("ro.serialno"),
            BatteryLevel = battery.Level,
            BatteryCharging = battery.Charging,
            BatteryTempC = battery.TempC,
            StorageUsedKb = storage?.UsedKb,
            StorageTotalKb = storage?.TotalKb,
            Resolution = ParseWmSize(wmSizeOutput),
            WifiIp = ParseWifiIp(wifiIpOutput),
        };
    }

    /// <summary>
    /// Ghép host + cổng thành endpoint `host:port`. Cho phép người dùng nhập luôn `host:port`
    /// vào ô host; nếu bỏ trống cổng thì dùng <paramref name="defaultPort"/>.
    /// </summary>
    public static bool TryBuildEndpoint(string? host, string? port, int defaultPort, out string endpoint, out string error)
    {
        endpoint = "";
        error = "";

        var h = (host ?? "").Trim();
        var p = (port ?? "").Trim();

        if (h.Length == 0)
        {
            error = "Chưa nhập địa chỉ IP của điện thoại.";
            return false;
        }
        if (h.Contains("://", StringComparison.Ordinal) || h.Contains('/') || h.Any(char.IsWhiteSpace))
        {
            error = "Địa chỉ IP không hợp lệ.";
            return false;
        }

        var colon = h.LastIndexOf(':');
        if (colon >= 0)
        {
            if (p.Length == 0) p = h[(colon + 1)..];
            h = h[..colon];
        }

        if (h.Length == 0)
        {
            error = "Chưa nhập địa chỉ IP của điện thoại.";
            return false;
        }
        if (p.Length == 0) p = defaultPort.ToString(CultureInfo.InvariantCulture);

        if (!int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var portNumber) || portNumber < 1 || portNumber > 65535)
        {
            error = "Cổng phải là số từ 1 đến 65535.";
            return false;
        }
        if (!Regex.IsMatch(h, @"^[A-Za-z0-9][A-Za-z0-9.\-]*$") || h.Contains("..", StringComparison.Ordinal) || h.Length > 253)
        {
            error = "Địa chỉ IP hoặc tên máy không hợp lệ.";
            return false;
        }

        endpoint = $"{h}:{portNumber}";
        return true;
    }

    /// <summary>Kiểm tra tên gói Android hợp lệ (ví dụ com.example.app).</summary>
    public static bool IsValidPackageName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        return Regex.IsMatch(name.Trim(), @"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$");
    }

    /// <summary>Kiểm tra chữ ký đầu tệp PNG.</summary>
    public static bool IsPng(byte[]? data) =>
        data is { Length: >= 8 } &&
        data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
        data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A;

    /// <summary>Danh sách tên gói từ output của `pm list packages`.</summary>
    public static List<string> ParsePackages(string? output)
    {
        var unique = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(output)) return new List<string>();
        foreach (var raw in output.Replace("\r", "").Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("package:", StringComparison.Ordinal)) continue;
            var name = line["package:".Length..].Trim();
            if (name.Length > 0) unique.Add(name);
        }
        var result = unique.ToList();
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    /// <summary>Diễn giải kết quả `adb install` thành thông báo tiếng Việt dễ hiểu.</summary>
    public static OperationOutcome InterpretInstall(string? output, int exitCode)
    {
        var text = (output ?? "").Replace("\r", "").Trim();
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (lines.Any(l => l.Equals("Success", StringComparison.OrdinalIgnoreCase)))
            return new OperationOutcome(true, "Cài đặt thành công.");

        var hints = new (string Code, string Message)[]
        {
            ("INSTALL_FAILED_UPDATE_INCOMPATIBLE", "Không thể ghi đè: ứng dụng đã cài có chữ ký khác. Hãy gỡ bản cũ trước rồi cài lại."),
            ("INSTALL_FAILED_VERSION_DOWNGRADE", "Phiên bản đang cài mới hơn. Bật tùy chọn “Cho phép hạ cấp (-d)” nếu muốn cài đè."),
            ("INSTALL_FAILED_INSUFFICIENT_STORAGE", "Điện thoại không đủ bộ nhớ trống để cài ứng dụng."),
            ("INSTALL_FAILED_USER_RESTRICTED", "Bị hệ thống chặn (thường gặp trên Xiaomi/MIUI): bật “Cài đặt qua USB” trong Tùy chọn nhà phát triển và đăng nhập tài khoản Mi."),
            ("INSTALL_FAILED_OLDER_SDK", "APK yêu cầu phiên bản Android cao hơn phiên bản đang chạy trên điện thoại."),
            ("INSTALL_FAILED_NO_MATCHING_ABIS", "APK không hỗ trợ kiến trúc CPU của điện thoại."),
            ("INSTALL_FAILED_DUPLICATE_PERMISSION", "APK khai báo quyền trùng với ứng dụng khác đã cài."),
            ("INSTALL_FAILED_TEST_ONLY", "APK là bản test-only nên bị từ chối cài đặt."),
            ("INSTALL_CANCELED_BY_USER", "Bạn đã từ chối cài đặt trên điện thoại."),
            ("INSTALL_PARSE_FAILED", "Tệp APK không hợp lệ hoặc bị hỏng."),
            ("INSTALL_FAILED_INVALID_APK", "Tệp APK không hợp lệ hoặc bị hỏng."),
            ("INSTALL_FAILED_INVALID_URI", "Không đọc được tệp APK trên máy tính."),
            ("device unauthorized", "Điện thoại chưa cấp quyền gỡ lỗi USB. Mở khóa điện thoại và chọn Cho phép."),
            ("device offline", "Thiết bị đang ngoại tuyến. Thử rút ra cắm lại cáp USB hoặc kết nối lại ADB không dây."),
            ("no devices/emulators found", "Không tìm thấy thiết bị nào đang kết nối."),
        };

        foreach (var (code, message) in hints)
            if (text.Contains(code, StringComparison.Ordinal))
                return new OperationOutcome(false, message);

        if (text.Contains("not found", StringComparison.OrdinalIgnoreCase) &&
            (text.Contains("device '", StringComparison.OrdinalIgnoreCase) || text.Contains("device \"", StringComparison.OrdinalIgnoreCase)))
            return new OperationOutcome(false, "Không tìm thấy thiết bị.");

        var failureLine = lines.FirstOrDefault(l => l.StartsWith("Failure", StringComparison.OrdinalIgnoreCase));
        if (failureLine != null)
            return new OperationOutcome(false, "Cài đặt thất bại: " + Truncate(failureLine, 220));

        if (exitCode != 0)
        {
            var last = lines.LastOrDefault();
            return new OperationOutcome(false, last is { Length: > 0 }
                ? "Cài đặt thất bại: " + Truncate(last, 220)
                : $"Cài đặt thất bại (mã thoát {exitCode}).");
        }

        return new OperationOutcome(false, "Cài đặt thất bại: adb không báo thành công.");
    }

    /// <summary>Diễn giải kết quả `adb connect`.</summary>
    public static OperationOutcome InterpretConnect(string? output, int exitCode)
    {
        var text = (output ?? "").Replace("\r", "").Trim();
        var lower = text.ToLowerInvariant();

        if (lower.Contains("already connected"))
            return new OperationOutcome(true, "Thiết bị đã được kết nối từ trước.");
        if (lower.Contains("failed to connect") || lower.Contains("cannot connect") || lower.Contains("unable to connect") ||
            lower.Contains("connection refused") || lower.Contains("timed out") || lower.Contains("no route to host") || lower.Contains("actively refused"))
            return new OperationOutcome(false, "Không kết nối được. Kiểm tra: điện thoại và máy tính cùng mạng Wi-Fi, đang bật “Gỡ lỗi không dây”, nhập đúng cổng kết nối (cổng này khác cổng ghép đôi).");
        if (lower.Contains("connected to") || (exitCode == 0 && lower.Contains("connected")))
            return new OperationOutcome(true, "Kết nối ADB không dây thành công.");
        if (lower.Contains("device") && lower.Contains("not found"))
            return new OperationOutcome(false, "Không tìm thấy thiết bị.");

        return new OperationOutcome(false, text.Length > 0 ? "Kết nối thất bại: " + Truncate(text, 220) : "Kết nối thất bại.");
    }

    /// <summary>Diễn giải kết quả `adb pair`.</summary>
    public static OperationOutcome InterpretPair(string? output, int exitCode)
    {
        var text = (output ?? "").Replace("\r", "").Trim();
        var lower = text.ToLowerInvariant();

        if (lower.Contains("successfully paired"))
            return new OperationOutcome(true, "Ghép đôi thành công.");
        if (lower.Contains("wrong password"))
            return new OperationOutcome(false, "Mã ghép đôi sai hoặc đã hết hạn. Mở lại hộp thoại “Ghép đôi thiết bị bằng mã” trên điện thoại để lấy mã mới.");
        if (lower.Contains("protocol fault") || lower.Contains("connection refused") || lower.Contains("failed to pair") ||
            lower.Contains("no route to host") || lower.Contains("timed out") || lower.Contains("actively refused"))
            return new OperationOutcome(false, "Ghép đôi thất bại. Kiểm tra IP, cổng ghép đôi và bảo đảm hộp thoại ghép đôi đang mở trên điện thoại.");
        if (lower.Contains("unknown command") || lower.Contains("is not supported"))
            return new OperationOutcome(false, "Phiên bản adb quá cũ, không hỗ trợ ghép đôi không dây. Hãy cập nhật platform-tools lên bản mới.");

        return new OperationOutcome(false, text.Length > 0 ? "Ghép đôi thất bại: " + Truncate(text, 220) : "Ghép đôi thất bại.");
    }

    /// <summary>Định dạng kích thước byte thành chuỗi dễ đọc (KB, MB, GB…).</summary>
    public static string FormatBytes(long bytes)
    {
        if (bytes < 0) return "—";
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        if (unit == 0) return $"{bytes} B";
        var format = value >= 100 ? "{0:0} {1}" : value >= 10 ? "{0:0.0} {1}" : "{0:0.00} {1}";
        return string.Format(CultureInfo.InvariantCulture, format, value, units[unit]);
    }

    /// <summary>Rút gọn văn bản dài để hiển thị.</summary>
    public static string Truncate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength) return text ?? "";
        return text[..Math.Max(0, maxLength - 1)].TrimEnd() + "…";
    }
}
