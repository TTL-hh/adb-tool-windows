namespace AdbTool.Core;

/// <summary>Một thiết bị ADB đang được adb nhìn thấy (USB hoặc không dây).</summary>
public sealed record AdbDevice(
    string Serial,
    string State,
    string? Model,
    string? Product,
    string? Device,
    string? TransportId)
{
    public bool IsWireless => Serial.Contains(':');
    public bool IsOnline => State == "device";
    public string DisplayName => string.IsNullOrWhiteSpace(Model) ? Serial : Model!;
    public string StateLabel => AdbParsers.DescribeState(State);
}

/// <summary>Kết quả một lệnh adb dạng văn bản.</summary>
public sealed record AdbResult(int ExitCode, string StdOut, string StdErr, bool TimedOut, bool Canceled = false)
{
    public bool Success => ExitCode == 0 && !TimedOut && !Canceled;

    /// <summary>Gộp stdout + stderr (bỏ phần rỗng), chuẩn hóa xuống dòng.</summary>
    public string Combined
    {
        get
        {
            var parts = new List<string>(2);
            if (!string.IsNullOrWhiteSpace(StdOut)) parts.Add(StdOut.Replace("\r\n", "\n").Replace('\r', '\n').Trim());
            if (!string.IsNullOrWhiteSpace(StdErr)) parts.Add(StdErr.Replace("\r\n", "\n").Replace('\r', '\n').Trim());
            return string.Join("\n", parts);
        }
    }

    /// <summary>Thông báo lỗi thân thiện để hiển thị cho người dùng.</summary>
    public string FailMessage
    {
        get
        {
            if (Canceled) return "Đã hủy lệnh.";
            if (TimedOut) return "Hết thời gian chờ lệnh adb.";
            var text = Combined;
            if (text.Length > 0) return text;
            return ExitCode != 0 ? $"adb thoát với mã {ExitCode}." : "adb không trả về kết quả.";
        }
    }
}

/// <summary>Kết quả chụp màn hình (dữ liệu PNG nhị phân).</summary>
public sealed record ScreenshotResult(byte[] Data, string StdErr, int ExitCode, bool TimedOut, bool Canceled = false)
{
    public bool HasPng => AdbParsers.IsPng(Data);
    public bool Success => ExitCode == 0 && !TimedOut && !Canceled && HasPng;

    public string FailMessage
    {
        get
        {
            if (Canceled) return "Đã hủy chụp màn hình.";
            if (TimedOut) return "Hết thời gian chờ khi chụp màn hình.";
            var err = (StdErr ?? "").Replace("\r", "").Trim();
            if (err.Length > 0) return err;
            if (Data.Length == 0) return "Thiết bị không trả về dữ liệu ảnh.";
            if (!HasPng) return "Dữ liệu nhận được không phải ảnh PNG hợp lệ (có thể thiết bị đang khóa màn hình).";
            return ExitCode != 0 ? $"adb thoát với mã {ExitCode}." : "Chụp màn hình thất bại.";
        }
    }
}

/// <summary>Thông tin pin lấy từ `dumpsys battery`.</summary>
public sealed record BatteryInfo(int? Level, bool? Charging, double? TempC);

/// <summary>Thông tin dung lượng lấy từ `df -k /data` (đơn vị KB).</summary>
public sealed record StorageInfo(long UsedKb, long TotalKb, long AvailableKb);

/// <summary>Thông tin tổng hợp của thiết bị hiển thị ở trang Tổng quan.</summary>
public sealed class DeviceDetails
{
    public string Manufacturer { get; set; } = "";
    public string Model { get; set; } = "";
    public string AndroidVersion { get; set; } = "";
    public string Sdk { get; set; } = "";
    public string Abi { get; set; } = "";
    public string Serial { get; set; } = "";
    public int? BatteryLevel { get; set; }
    public bool? BatteryCharging { get; set; }
    public double? BatteryTempC { get; set; }
    public long? StorageUsedKb { get; set; }
    public long? StorageTotalKb { get; set; }
    public string Resolution { get; set; } = "";
    public string WifiIp { get; set; } = "";
}

/// <summary>Kết quả diễn giải một thao tác (cài đặt, kết nối, ghép đôi…).</summary>
public sealed record OperationOutcome(bool Success, string Message);
