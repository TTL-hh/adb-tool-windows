using AdbTool.Core;

// Bộ kiểm thử tối giản (không cần NuGet): chạy bằng `dotnet run --project tests/AdbTool.Tests`.
var passed = 0;
var failed = 0;

void Check(string name, bool condition, string? detail = null)
{
    if (condition) { passed++; return; }
    failed++;
    Console.WriteLine($"  FAIL  {name}" + (detail is null ? "" : $"  → {detail}"));
}

void Eq<T>(string name, T expected, T actual) =>
    Check(name, EqualityComparer<T>.Default.Equals(expected, actual), $"mong đợi [{expected}], nhận [{actual}]");

void Section(string title) => Console.WriteLine($"\n[{title}]");

// ───────────────────────── ParseDevices ─────────────────────────
Section("ParseDevices");
{
    var sample = """
        * daemon not running; starting now at tcp:5037
        * daemon started successfully
        List of devices attached
        R58M12ABCDE            device product:beyond1q model:SM_G973F device:beyond1q transport_id:1
        192.168.1.7:5555       device product:beyond1 model:SM_G973F device:beyond1 transport_id:4
        emulator-5554          offline transport_id:2
        9A0X12345              unauthorized usb:1-3 transport_id:3
        ABC123                 no permissions (user in plugdev group; are your udev rules wrong?); see [http://developer.android.com/tools/device.html] usb:1-2 transport_id:5

        """;

    var devices = AdbParsers.ParseDevices(sample);
    Eq("số thiết bị", 5, devices.Count);
    Eq("serial đầu", "R58M12ABCDE", devices[0].Serial);
    Eq("trạng thái đầu", "device", devices[0].State);
    Eq("model thay _ bằng khoảng trắng", "SM G973F", devices[0].Model);
    Eq("transport id", "1", devices[0].TransportId);
    Check("không phải wireless", !devices[0].IsWireless);
    Check("online", devices[0].IsOnline && devices[0].DisplayName == "SM G973F");

    Eq("serial wifi", "192.168.1.7:5555", devices[1].Serial);
    Check("là wireless", devices[1].IsWireless);

    Eq("offline", "offline", devices[2].State);
    Eq("unauthorized", "unauthorized", devices[3].State);
    Eq("no permissions state", "no permissions", devices[4].State);
    Check("no permissions không bị trộn key:value", devices[4].TransportId == "5", devices[4].TransportId ?? "null");

    Eq("output rỗng", 0, AdbParsers.ParseDevices("").Count);
    Eq("chỉ có header", 0, AdbParsers.ParseDevices("List of devices attached\n\n").Count);
}

// ───────────────────────── DescribeState ─────────────────────────
Section("DescribeState");
{
    Eq("device", "Trực tuyến", AdbParsers.DescribeState("device"));
    Eq("unauthorized", "Chưa cấp quyền USB", AdbParsers.DescribeState("unauthorized"));
    Eq("offline", "Ngoại tuyến", AdbParsers.DescribeState("offline"));
    Eq("không rõ", "Không rõ", AdbParsers.DescribeState(""));
    Eq("lạ giữ nguyên", "weird-state", AdbParsers.DescribeState("weird-state"));
}

// ───────────────────────── ParseGetProp ─────────────────────────
Section("ParseGetProp");
{
    var props = AdbParsers.ParseGetProp("""
        [ro.product.model]: [SM-G973F]
        [ro.product.manufacturer]: [samsung]
        [ro.build.version.release]: [14]
        [empty.key]: []
        [weird]: [a [b] c]
        garbage line
        """);
    Eq("model", "SM-G973F", props["ro.product.model"]);
    Eq("manufacturer", "samsung", props["ro.product.manufacturer"]);
    Eq("release", "14", props["ro.build.version.release"]);
    Eq("giá trị rỗng", "", props["empty.key"]);
    Check("giá trị chứa ngoặc vuông", props.TryGetValue("weird", out var weird) && weird == "a [b] c", weird ?? "null");
    Eq("output rỗng", 0, AdbParsers.ParseGetProp(null).Count);
}

// ───────────────────────── Battery ─────────────────────────
Section("ParseBattery");
{
    var charging = AdbParsers.ParseBattery("""
        Current Battery Service state:
          AC powered: false
          USB powered: true
          Wireless powered: false
          status: 2
          health: 2
          present: true
          level: 85
          scale: 100
          voltage: 4200
          temperature: 290
          technology: Li-ion
        """);
    Eq("level", 85, charging.Level);
    Eq("đang sạc", true, charging.Charging);
    Check("nhiệt độ 29.0°C", charging.TempC is > 28.99 and < 29.01, charging.TempC?.ToString());

    var discharging = AdbParsers.ParseBattery("level: 40\nstatus: 3\ntemperature: 355\n");
    Eq("level xả", 40, discharging.Level);
    Eq("không sạc", false, discharging.Charging);
    Check("nhiệt độ 35.5°C", discharging.TempC is > 35.49 and < 35.51, discharging.TempC?.ToString());

    var full = AdbParsers.ParseBattery("level: 100\nstatus: 5\n");
    Eq("đầy pin coi như đang sạc", true, full.Charging);

    var unknown = AdbParsers.ParseBattery("");
    Eq("không có level", null, unknown.Level);
    Eq("không rõ sạc", null, unknown.Charging);

    var poweredOnly = AdbParsers.ParseBattery("AC powered: true\nUSB powered: false\nlevel: 50\n");
    Eq("suy ra đang sạc từ AC powered", true, poweredOnly.Charging);
}

// ───────────────────────── Storage / df ─────────────────────────
Section("ParseDf");
{
    var normal = AdbParsers.ParseDf("""
        Filesystem       1K-blocks     Used Available Use% Mounted on
        /dev/block/dm-11 110318480 63236572  46421192  58% /data
        """);
    Check("có kết quả", normal is not null);
    Eq("total", 110318480L, normal!.TotalKb);
    Eq("used", 63236572L, normal.UsedKb);
    Eq("available", 46421192L, normal.AvailableKb);

    // Trường hợp tên filesystem dài bị xuống dòng
    var wrapped = AdbParsers.ParseDf("""
        Filesystem           1K-blocks      Used Available Use% Mounted on
        /dev/block/platform/soc/1d84000.ufshc/by-name/userdata
                             110318480  63236572  46421192  58% /data
        """);
    Check("df xuống dòng", wrapped is not null && wrapped.TotalKb == 110318480L && wrapped.UsedKb == 63236572L);

    Eq("df rỗng", null, AdbParsers.ParseDf(""));
    Eq("df chỉ header", null, AdbParsers.ParseDf("Filesystem 1K-blocks Used Available Use% Mounted on"));
}

// ───────────────────────── wm size, wifi ip ─────────────────────────
Section("ParseWmSize / ParseWifiIp");
{
    Eq("chỉ physical", "1080x2340", AdbParsers.ParseWmSize("Physical size: 1080x2340\n"));
    Eq("ưu tiên override", "720x1560", AdbParsers.ParseWmSize("Physical size: 1080x2340\nOverride size: 720x1560\n"));
    Eq("không có", "", AdbParsers.ParseWmSize("garbage"));

    Eq("ip kiểu mới", "192.168.1.23", AdbParsers.ParseWifiIp("21: wlan0: <BROADCAST> mtu 1500\n    inet 192.168.1.23/24 brd 192.168.1.255 scope global wlan0\n"));
    Eq("ip kiểu cũ", "10.0.0.8", AdbParsers.ParseWifiIp("    inet addr:10.0.0.8  Bcast:10.0.0.255  Mask:255.255.255.0\n"));
    Eq("bỏ loopback", "172.16.0.9", AdbParsers.ParseWifiIp("inet 127.0.0.1/8 scope host lo\ninet 172.16.0.9/16 scope global wlan0\n"));
    Eq("không có ip", "", AdbParsers.ParseWifiIp(""));
}

// ───────────────────────── BuildDetails ─────────────────────────
Section("BuildDetails");
{
    var props = AdbParsers.ParseGetProp("[ro.product.model]: [Pixel 8]\n[ro.product.manufacturer]: [Google]\n[ro.build.version.release]: [15]\n[ro.build.version.sdk]: [35]\n[ro.product.cpu.abi]: [arm64-v8a]\n[ro.serialno]: [ABC]\n");
    var details = AdbParsers.BuildDetails(
        props,
        "level: 77\nstatus: 3\ntemperature: 310\n",
        "Filesystem 1K-blocks Used Available Use% Mounted on\n/dev/block/dm-1 100000 40000 60000 40% /data\n",
        "Physical size: 1080x2400\n",
        "inet 192.168.0.5/24 brd 192.168.0.255 scope global wlan0\n");
    Eq("model", "Pixel 8", details.Model);
    Eq("hãng", "Google", details.Manufacturer);
    Eq("android", "15", details.AndroidVersion);
    Eq("sdk", "35", details.Sdk);
    Eq("abi", "arm64-v8a", details.Abi);
    Eq("pin", 77, details.BatteryLevel);
    Eq("sạc", false, details.BatteryCharging);
    Eq("storage used", 40000L, details.StorageUsedKb);
    Eq("storage total", 100000L, details.StorageTotalKb);
    Eq("resolution", "1080x2400", details.Resolution);
    Eq("ip", "192.168.0.5", details.WifiIp);
}

// ───────────────────────── TryBuildEndpoint ─────────────────────────
Section("TryBuildEndpoint");
{
    bool Ok(string? host, string? port, int defaultPort, out string endpoint) =>
        AdbParsers.TryBuildEndpoint(host, port, defaultPort, out endpoint, out _);

    Check("ip + cổng rỗng dùng mặc định", Ok("192.168.1.5", "", 5555, out var e1) && e1 == "192.168.1.5:5555", e1);
    Check("ip + cổng cụ thể", Ok("192.168.1.5", "37099", 5555, out var e2) && e2 == "192.168.1.5:37099", e2);
    Check("ip:cổng trong ô ip", Ok("192.168.1.5:40000", "", 5555, out var e3) && e3 == "192.168.1.5:40000", e3);
    Check("ip:cổng trong ô ip, cổng riêng ưu tiên", Ok("192.168.1.5:40000", "1234", 5555, out var e4) && e4 == "192.168.1.5:1234", e4);
    Check("cắt khoảng trắng", Ok("  10.0.0.2 ", " 5555 ", 5555, out var e5) && e5 == "10.0.0.2:5555", e5);

    Check("thiếu ip", !Ok("", "5555", 5555, out _));
    Check("cổng chữ", !Ok("10.0.0.2", "abc", 5555, out _));
    Check("cổng 0", !Ok("10.0.0.2", "0", 5555, out _));
    Check("cổng quá lớn", !Ok("10.0.0.2", "70000", 5555, out _));
    Check("có scheme", !Ok("http://10.0.0.2", "", 5555, out _));
    Check("có khoảng trắng giữa", !Ok("10.0.0.2 abc", "", 5555, out _));
    Check("chỉ có :5555", !Ok(":5555", "", 5555, out _));

    Check("lỗi có thông báo", !AdbParsers.TryBuildEndpoint("", "", 5555, out _, out var err) && err.Length > 0);
}

// ───────────────────────── Package / Packages ─────────────────────────
Section("Package");
{
    Check("hợp lệ", AdbParsers.IsValidPackageName("com.example.app"));
    Check("hợp lệ có số/gạch dưới", AdbParsers.IsValidPackageName("com.example.my_app2"));
    Check("thiếu dấu chấm", !AdbParsers.IsValidPackageName("comexample"));
    Check("bắt đầu bằng số", !AdbParsers.IsValidPackageName("com.1example"));
    Check("có khoảng trắng", !AdbParsers.IsValidPackageName("com.example. app"));
    Check("rỗng", !AdbParsers.IsValidPackageName(""));

    var packages = AdbParsers.ParsePackages("package:com.zeta.app\npackage:com.alpha.app\ngarbage\npackage:com.alpha.app\n");
    Eq("số gói (bỏ trùng + sắp xếp)", 2, packages.Count);
    Eq("gói đầu sau sắp xếp", "com.alpha.app", packages[0]);
}

// ───────────────────────── Install interpretation ─────────────────────────
Section("InterpretInstall");
{
    var ok = AdbParsers.InterpretInstall("Performing Streamed Install\nSuccess\n", 0);
    Check("thành công", ok.Success && ok.Message.Contains("thành công"));

    var signature = AdbParsers.InterpretInstall("Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE: Package x signatures do not match]", 1);
    Check("chữ ký khác", !signature.Success && signature.Message.Contains("chữ ký"));

    var downgrade = AdbParsers.InterpretInstall("Failure [INSTALL_FAILED_VERSION_DOWNGRADE]", 1);
    Check("hạ cấp", !downgrade.Success && downgrade.Message.Contains("hạ cấp"));

    var storage = AdbParsers.InterpretInstall("Failure [INSTALL_FAILED_INSUFFICIENT_STORAGE]", 1);
    Check("hết bộ nhớ", !storage.Success && storage.Message.Contains("bộ nhớ"));

    var restricted = AdbParsers.InterpretInstall("Failure [INSTALL_FAILED_USER_RESTRICTED: Install canceled by user]", 1);
    Check("bị chặn", !restricted.Success && restricted.Message.Contains("Xiaomi"));

    var unauthorized = AdbParsers.InterpretInstall("adb: device unauthorized.\nThis adb server's $ADB_VENDOR_KEYS is not set", 1);
    Check("chưa cấp quyền", !unauthorized.Success && unauthorized.Message.Contains("chưa cấp quyền"));

    var notFound = AdbParsers.InterpretInstall("adb: device 'abc' not found", 1);
    Check("không tìm thấy thiết bị", !notFound.Success && notFound.Message.Contains("Không tìm thấy thiết bị"));

    var generic = AdbParsers.InterpretInstall("Failure [SOMETHING_NEW]", 1);
    Check("failure lạ", !generic.Success && generic.Message.Contains("SOMETHING_NEW"));

    var empty = AdbParsers.InterpretInstall("", 0);
    Check("không báo Success thì coi như thất bại", !empty.Success);
}

// ───────────────────────── Connect / Pair interpretation ─────────────────────────
Section("InterpretConnect / InterpretPair");
{
    Check("connected", AdbParsers.InterpretConnect("connected to 192.168.1.5:5555", 0).Success);
    Check("already connected", AdbParsers.InterpretConnect("already connected to 192.168.1.5:5555", 0).Success);
    var refused = AdbParsers.InterpretConnect("cannot connect to 192.168.1.5:5555: No connection could be made because the target machine actively refused it. (10061)", 1);
    Check("refused thất bại + gợi ý", !refused.Success && refused.Message.Contains("Wi-Fi"));
    Check("failed to connect", !AdbParsers.InterpretConnect("failed to connect to '192.168.1.5:5555': Connection refused", 1).Success);
    Check("empty thất bại", !AdbParsers.InterpretConnect("", 1).Success);

    Check("paired", AdbParsers.InterpretPair("Successfully paired to 192.168.1.5:37099 [guid=adb-abc]", 0).Success);
    var wrong = AdbParsers.InterpretPair("Failed: Wrong password or connection was dropped.", 1);
    Check("sai mã", !wrong.Success && wrong.Message.Contains("Mã ghép đôi sai"));
    var pairFail = AdbParsers.InterpretPair("error: protocol fault (couldn't read status): Connection reset by peer", 1);
    Check("protocol fault", !pairFail.Success && pairFail.Message.Contains("Ghép đôi thất bại"));
    var oldAdb = AdbParsers.InterpretPair("adb: unknown command pair", 1);
    Check("adb cũ", !oldAdb.Success && oldAdb.Message.Contains("quá cũ"));
}

// ───────────────────────── PNG / FormatBytes / Truncate ─────────────────────────
Section("PNG / Format / Truncate");
{
    var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13 };
    Check("PNG hợp lệ", AdbParsers.IsPng(png));
    Check("không phải PNG", !AdbParsers.IsPng(new byte[] { 0x89, 0x50, 0, 0, 0, 0, 0, 0 }));
    Check("rỗng", !AdbParsers.IsPng(Array.Empty<byte>()));
    Check("null", !AdbParsers.IsPng(null));

    Eq("0 B", "0 B", AdbParsers.FormatBytes(0));
    Eq("512 B", "512 B", AdbParsers.FormatBytes(512));
    Eq("1.50 KB", "1.50 KB", AdbParsers.FormatBytes(1536));
    Eq("10.0 MB", "10.0 MB", AdbParsers.FormatBytes(10 * 1024 * 1024));
    Eq("1.50 GB", "1.50 GB", AdbParsers.FormatBytes((long)(1.5 * 1024 * 1024 * 1024)));
    Eq("100 GB", "100 GB", AdbParsers.FormatBytes(100L * 1024 * 1024 * 1024));
    Eq("âm", "—", AdbParsers.FormatBytes(-1));

    Eq("truncate ngắn", "abc", AdbParsers.Truncate("abc", 10));
    Eq("truncate dài", "abcdefghi…", AdbParsers.Truncate("abcdefghijklmnop", 10));
    Eq("truncate null", "", AdbParsers.Truncate(null!, 5));
}

// ───────────────────────── AppSettings ─────────────────────────
Section("AppSettings");
{
    var dir = Path.Combine(Path.GetTempPath(), "adbtool-test-" + Guid.NewGuid().ToString("N"));
    var path = Path.Combine(dir, "nested", "settings.json");
    try
    {
        var missing = AppSettings.Load(path);
        Check("tệp chưa có → mặc định", missing.ScreenshotFolder.Length > 0 && missing.LastPushFolder == "/sdcard/Download" && missing.OpenScreenshotAfterCapture);

        var s = new AppSettings
        {
            AdbPath = @"C:\tools\adb.exe",
            ScreenshotFolder = @"D:\Anh",
            OpenScreenshotAfterCapture = false,
            LastPairHost = "192.168.1.9",
            LastPairPort = "37099",
            LastConnectEndpoint = "192.168.1.9:41234",
            LastPushFolder = "/sdcard/Documents",
            LastPullRemote = "/sdcard/DCIM/",
            LastPullLocal = @"D:\anh",
            LastInstallFolder = @"D:\apk",
        };
        s.Save(path);
        var loaded = AppSettings.Load(path);
        Eq("adb path", @"C:\tools\adb.exe", loaded.AdbPath);
        Eq("thư mục ảnh", @"D:\Anh", loaded.ScreenshotFolder);
        Eq("mở ảnh sau chụp", false, loaded.OpenScreenshotAfterCapture);
        Eq("pair host", "192.168.1.9", loaded.LastPairHost);
        Eq("pair port", "37099", loaded.LastPairPort);
        Eq("connect endpoint", "192.168.1.9:41234", loaded.LastConnectEndpoint);
        Eq("push folder", "/sdcard/Documents", loaded.LastPushFolder);
        Eq("pull remote", "/sdcard/DCIM/", loaded.LastPullRemote);
        Eq("pull local", @"D:\anh", loaded.LastPullLocal);
        Eq("install folder", @"D:\apk", loaded.LastInstallFolder);

        File.WriteAllText(path, "{ not valid json !!!");
        var corrupt = AppSettings.Load(path);
        Check("json hỏng → mặc định", corrupt.LastPushFolder == "/sdcard/Download" && corrupt.AdbPath is null);

        File.WriteAllText(path, "{\"ScreenshotFolder\": null, \"LastPairHost\": null, \"LastPullRemote\": \"\"}");
        var partial = AppSettings.Load(path);
        Check("trường null/rỗng được chuẩn hóa", partial.ScreenshotFolder.Length > 0 && partial.LastPairHost == "" && partial.LastPullRemote == "/sdcard/Download/");
    }
    finally
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { /* bỏ qua */ }
    }
}

// ───────────────────────── AdbLocator + AdbClient thật ─────────────────────────
Section("AdbLocator / AdbClient");
{
    var adb = AdbLocator.Find();
    if (adb is null)
    {
        Console.WriteLine("  (Bỏ qua kiểm thử adb thật: không tìm thấy adb.exe trên máy này)");
    }
    else
    {
        Check("tìm thấy adb.exe", File.Exists(adb), adb);
        Check("đường dẫn cấu hình được ưu tiên", AdbLocator.Find(adb) == Path.GetFullPath(adb));
        Check("đường dẫn cấu hình sai → tìm lại", AdbLocator.Find(@"C:\khong-ton-tai\adb.exe") == Path.GetFullPath(adb));

        var client = new AdbClient(adb);
        var version = await client.VersionAsync();
        Check("adb version thành công", version.Success && version.Combined.Contains("Android Debug Bridge"), version.FailMessage);
        Check("version không ghi log mặc định", version.StdOut.Length > 0);

        var devices = await client.DevicesAsync();
        Check("adb devices thành công", devices.Success && devices.StdOut.Contains("List of devices"), devices.FailMessage);

        string? loggedCmd = null;
        AdbResult? loggedResult = null;
        client.CommandLogged += (cmd, res) => { loggedCmd = cmd; loggedResult = res; };
        var bad = await client.ShellAsync("thiet-bi-khong-ton-tai-xyz", "echo hi");
        Check("serial sai → thất bại", !bad.Success, bad.Combined);
        Check("sự kiện ghi log được phát", loggedCmd is not null && loggedCmd.StartsWith("adb -s ") && loggedCmd.Contains("shell \"echo hi\""), loggedCmd ?? "null");
        Check("kết quả log khớp", loggedResult is not null && !loggedResult.Success);

        var noAdb = new AdbClient("");
        var noAdbResult = await noAdb.DevicesAsync();
        Check("chưa cấu hình adb → lỗi rõ ràng", !noAdbResult.Success && noAdbResult.Combined.Contains("adb.exe"), noAdbResult.FailMessage);
        var badPath = new AdbClient(@"C:\khong-ton-tai\adb.exe");
        Check("HasAdb false với đường dẫn sai", !badPath.HasAdb);
        var shot = await noAdb.CaptureScreenshotAsync("x");
        Check("chụp màn hình khi thiếu adb → lỗi", !shot.Success && shot.FailMessage.Length > 0);
    }
}

Console.WriteLine($"\nKết quả: {passed} đạt, {failed} lỗi.");
return failed == 0 ? 0 : 1;
