using AdbTool.Core;

namespace AdbTool.App.Pages;

/// <summary>Trang tổng quan: thông tin thiết bị và thao tác nhanh.</summary>
internal sealed class OverviewPage : PageBase
{
    public override string Title => "Tổng quan";
    public override string Subtitle => "Thông tin thiết bị đang chọn và thao tác nhanh";

    private sealed class Metric
    {
        public required Label Value { get; init; }
        public required Label Sub { get; init; }
        public LineBar? Bar { get; init; }
    }

    private readonly EmptyState _empty;
    private readonly TableLayoutPanel _root;
    private readonly Metric _mDevice, _mAndroid, _mBattery, _mStorage, _mScreen, _mWifi;
    private CancellationTokenSource? _cts;

    public OverviewPage(MainForm host) : base(host)
    {
        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 250f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

        _mDevice = BuildMetric("Thiết bị");
        _mAndroid = BuildMetric("Android");
        _mBattery = BuildMetric("Pin");
        _mStorage = BuildMetric("Bộ nhớ trong", withBar: true);
        _mScreen = BuildMetric("Màn hình");
        _mWifi = BuildMetric("Wi-Fi");

        Metric[] metrics = { _mDevice, _mAndroid, _mBattery, _mStorage, _mScreen, _mWifi };
        for (var i = 0; i < metrics.Length; i++)
        {
            var col = i % 3;
            var row = i / 3;
            var card = FindCard(metrics[i]);
            card.Margin = new Padding(0, 0, col < 2 ? 12 : 0, row == 0 ? 12 : 0);
            grid.Controls.Add(card, col, row);
        }

        _root.Controls.Add(grid, 0, 0);
        _root.Controls.Add(BuildQuickActions(), 0, 1);
        Controls.Add(_root);

        _empty = new EmptyState(
            "Chưa kết nối thiết bị",
            "Cắm điện thoại qua cáp USB (đã bật Gỡ lỗi USB và chọn Cho phép trên điện thoại), hoặc mở mục “Kết nối” để dùng ADB không dây.",
            "Làm mới",
            () => _ = Host.RefreshDevicesAsync(true));
        Controls.Add(_empty);
        _empty.BringToFront();
    }

    private readonly Dictionary<Metric, RoundedPanel> _cards = new();

    private RoundedPanel FindCard(Metric metric) => _cards[metric];

    private Metric BuildMetric(string caption, bool withBar = false)
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            BorderColor = Theme.BorderSoft,
            CornerRadius = 12,
            Margin = new Padding(0, 0, 12, 12),
        };

        var cap = Ui.Label(caption.ToUpperInvariant(), Theme.SmallBold, Theme.Muted);
        cap.Location = new Point(16, 12);

        var value = new Label
        {
            Text = "—",
            Font = Theme.Big,
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(16, 36),
            Size = new Size(200, 28),
            UseMnemonic = false,
        };

        var sub = new Label
        {
            Text = "",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            AutoSize = false,
            AutoEllipsis = true,
            Location = new Point(16, 66),
            Size = new Size(200, 18),
            UseMnemonic = false,
        };

        card.Controls.Add(cap);
        card.Controls.Add(value);
        card.Controls.Add(sub);

        LineBar? bar = null;
        if (withBar)
        {
            bar = new LineBar { Location = new Point(16, 94), Height = 5, Width = 180 };
            card.Controls.Add(bar);
        }

        card.Resize += (_, _) =>
        {
            var width = Math.Max(40, card.ClientSize.Width - 32);
            value.Width = width;
            sub.Width = width;
            if (bar is not null) bar.Width = width;
        };

        var metric = new Metric { Value = value, Sub = sub, Bar = bar };
        _cards[metric] = card;
        return metric;
    }

    private RoundedPanel BuildQuickActions()
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            BorderColor = Theme.BorderSoft,
            CornerRadius = 12,
            Margin = new Padding(0, 0, 0, 10),
        };

        var cap = Ui.Label("THAO TÁC NHANH", Theme.SmallBold, Theme.Muted);
        cap.Location = new Point(16, 12);
        card.Controls.Add(cap);

        var flow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Location = new Point(13, 38),
        };

        var shot = Ui.Button("Chụp màn hình", ButtonStyle.Primary, 130);
        shot.Click += (_, _) => Host.ShowPage(typeof(ScreenshotPage));
        var install = Ui.Button("Cài ứng dụng", ButtonStyle.Secondary, 118);
        install.Click += (_, _) => Host.ShowPage(typeof(InstallPage));
        var wireless = Ui.Button("Kết nối ADB không dây", ButtonStyle.Secondary, 172);
        wireless.Click += (_, _) => Host.ShowPage(typeof(ConnectPage));
        var reboot = Ui.Button("Khởi động lại", ButtonStyle.Danger, 122);
        reboot.Click += (_, _) => ConfirmReboot();

        foreach (var button in new[] { shot, install, wireless, reboot })
        {
            button.Height = 36;
            button.Margin = new Padding(0, 0, 8, 0);
            flow.Controls.Add(button);
        }

        card.Controls.Add(flow);
        card.Resize += (_, _) => flow.Width = Math.Max(100, card.ClientSize.Width - 26);
        return card;
    }

    private async void ConfirmReboot()
    {
        if (!RequireAdb() || !RequireOnlineDevice(out var serial)) return;
        var device = Host.CurrentDevice;
        var answer = MessageBox.Show(
            this,
            $"Khởi động lại {device?.DisplayName ?? serial}?\nThiết bị sẽ mất kết nối một lúc rồi tự khởi động lại.",
            "Khởi động lại thiết bị",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        Host.SetStatus("Đang gửi lệnh khởi động lại…");
        var result = await Host.Adb.RebootAsync(serial);
        if (result.Success)
        {
            Host.SetStatus("Đã gửi lệnh khởi động lại. Thiết bị sẽ kết nối lại sau ít phút.", StatusKind.Success);
        }
        else
        {
            Host.SetStatus("Không khởi động lại được: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 120), StatusKind.Error);
        }
    }

    // ───────────────────────── Tải thông tin thiết bị ─────────────────────────

    public override Task ActivateAsync() => ReloadAsync();

    public override void OnCurrentDeviceChanged()
    {
        if (Visible) _ = ReloadSafeAsync();
    }

    private async Task ReloadSafeAsync()
    {
        try { await ReloadAsync(); }
        catch { /* bỏ qua lỗi khi trang đang đóng */ }
    }

    private async Task ReloadAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        var device = Host.CurrentDevice;
        if (device is null || !Host.Adb.HasAdb)
        {
            ShowNotConnected();
            return;
        }
        if (!device.IsOnline)
        {
            ShowNotReady(device);
            return;
        }

        _empty.Visible = false;
        _root.Visible = true;
        _root.BringToFront();

        var serial = device.Serial;
        _mDevice.Value.Text = device.DisplayName;
        _mDevice.Sub.Text = "Đang đọc thông tin…";

        var adb = Host.Adb;
        try
        {
            var propsTask = adb.ShellAsync(serial, "getprop", 15000, ct, log: false);
            var batteryTask = adb.ShellAsync(serial, "dumpsys battery", 10000, ct, log: false);
            var dfTask = adb.ShellAsync(serial, "df -k /data", 10000, ct, log: false);
            var wmTask = adb.ShellAsync(serial, "wm size", 10000, ct, log: false);
            var ipTask = adb.ShellAsync(serial, "ip -f inet addr show wlan0", 10000, ct, log: false);

            await Task.WhenAll(propsTask, batteryTask, dfTask, wmTask, ipTask);
            if (ct.IsCancellationRequested || Host.DeviceSerial != serial || !Visible) return;

            if (!propsTask.Result.Success)
            {
                Host.SetStatus("Không đọc được thông tin thiết bị: " + AdbParsers.Truncate(propsTask.Result.FailMessage.Replace('\n', ' '), 100), StatusKind.Warning);
                return;
            }

            var props = AdbParsers.ParseGetProp(propsTask.Result.StdOut);
            var details = AdbParsers.BuildDetails(props, batteryTask.Result.StdOut, dfTask.Result.StdOut, wmTask.Result.StdOut, ipTask.Result.StdOut);
            ApplyDetails(device, details);
        }
        catch (OperationCanceledException)
        {
            // bị hủy do thiết bị đổi hoặc tải lại
        }
    }

    private void ShowNotConnected()
    {
        _root.Visible = false;
        _empty.Visible = true;
        _empty.BringToFront();
        if (!Host.Adb.HasAdb)
        {
            _empty.SetText(
                "Chưa tìm thấy adb.exe",
                "ADB Tool cần adb.exe để làm việc. Mở mục “Kết nối” để chọn đường dẫn adb.exe hoặc cài Android SDK Platform-Tools.");
        }
        else
        {
            _empty.SetText(
                "Chưa kết nối thiết bị",
                "Cắm điện thoại qua cáp USB (đã bật Gỡ lỗi USB và chọn Cho phép trên điện thoại), hoặc mở mục “Kết nối” để dùng ADB không dây.");
        }
    }

    private void ShowNotReady(AdbDevice device)
    {
        _root.Visible = false;
        _empty.Visible = true;
        _empty.BringToFront();
        switch (device.State)
        {
            case "unauthorized":
                _empty.SetText(
                    "Cần cấp quyền gỡ lỗi USB",
                    "Mở khóa điện thoại, nhìn hộp thoại “Cho phép gỡ lỗi USB?” và chọn Cho phép. Nếu không thấy hộp thoại, hãy rút cáp rồi cắm lại.");
                break;
            case "offline":
                _empty.SetText(
                    "Thiết bị đang ngoại tuyến",
                    "Thử rút rồi cắm lại cáp USB, hoặc ngắt và kết nối lại ADB không dây trong mục “Kết nối”.");
                break;
            default:
                _empty.SetText(
                    $"Thiết bị {device.DisplayName} chưa sẵn sàng",
                    $"Trạng thái hiện tại: {device.StateLabel}. Hãy kiểm tra điện thoại rồi bấm Làm mới.");
                break;
        }
    }

    private void ApplyDetails(AdbDevice device, DeviceDetails details)
    {
        var model = string.IsNullOrWhiteSpace(details.Model) ? device.DisplayName : details.Model;
        _mDevice.Value.Text = model;
        var maker = string.IsNullOrWhiteSpace(details.Manufacturer) ? "" : details.Manufacturer + " · ";
        var serial = string.IsNullOrWhiteSpace(details.Serial) ? device.Serial : details.Serial;
        _mDevice.Sub.Text = maker + "SN " + serial;

        _mAndroid.Value.Text = string.IsNullOrWhiteSpace(details.AndroidVersion) ? "—" : "Android " + details.AndroidVersion;
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(details.Sdk)) parts.Add("API " + details.Sdk);
        if (!string.IsNullOrWhiteSpace(details.Abi)) parts.Add(details.Abi);
        _mAndroid.Sub.Text = parts.Count > 0 ? string.Join(" · ", parts) : "Không rõ phiên bản";

        if (details.BatteryLevel is int level)
        {
            _mBattery.Value.Text = level + "%";
            var batteryParts = new List<string>();
            if (details.BatteryCharging == true) batteryParts.Add("Đang sạc");
            else if (details.BatteryCharging == false) batteryParts.Add("Đang dùng pin");
            if (details.BatteryTempC is double temp) batteryParts.Add($"{temp:0.0}°C");
            _mBattery.Sub.Text = batteryParts.Count > 0 ? string.Join(" · ", batteryParts) : "Không rõ trạng thái sạc";
        }
        else
        {
            _mBattery.Value.Text = "—";
            _mBattery.Sub.Text = "Không đọc được thông tin pin";
        }

        if (details.StorageUsedKb is long usedKb && details.StorageTotalKb is long totalKb && totalKb > 0)
        {
            var used = usedKb * 1024L;
            var total = totalKb * 1024L;
            _mStorage.Value.Text = $"{AdbParsers.FormatBytes(used)} / {AdbParsers.FormatBytes(total)}";
            _mStorage.Sub.Text = $"Còn trống {AdbParsers.FormatBytes(Math.Max(0, total - used))}";
            if (_mStorage.Bar is not null) _mStorage.Bar.Value = (float)Math.Clamp((double)used / total, 0d, 1d);
        }
        else
        {
            _mStorage.Value.Text = "—";
            _mStorage.Sub.Text = "Không đọc được dung lượng";
            if (_mStorage.Bar is not null) _mStorage.Bar.Value = 0f;
        }

        _mScreen.Value.Text = string.IsNullOrWhiteSpace(details.Resolution) ? "—" : details.Resolution.Replace("x", " × ");
        _mScreen.Sub.Text = "Độ phân giải màn hình hiện tại";

        if (!string.IsNullOrWhiteSpace(details.WifiIp))
        {
            _mWifi.Value.Text = details.WifiIp;
            _mWifi.Sub.Text = "Địa chỉ IP Wi-Fi (wlan0)";
        }
        else
        {
            _mWifi.Value.Text = "Chưa có IP";
            _mWifi.Sub.Text = "Bật Wi-Fi để dùng ADB không dây";
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
        base.Dispose(disposing);
    }
}
