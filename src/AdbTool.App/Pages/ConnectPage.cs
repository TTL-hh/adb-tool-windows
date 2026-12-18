using System.Text.RegularExpressions;
using AdbTool.Core;

namespace AdbTool.App.Pages;

/// <summary>Trang kết nối: danh sách thiết bị, ghép đôi/kết nối ADB không dây và cấu hình adb.exe.</summary>
internal sealed class ConnectPage : PageBase
{
    public override string Title => "Kết nối";
    public override string Subtitle => "Thiết bị USB, ADB không dây và đường dẫn adb.exe";

    private readonly RoundedPanel _deviceCard, _wirelessCard, _tcpipCard, _adbCard;
    private readonly ListView _deviceList;
    private readonly Label _noDevicesLabel;
    private readonly TextBox _ipBox, _pairPortBox, _pairCodeBox, _connectBox, _tcpipPortBox, _adbPathBox;
    private readonly RoundedButton _pairBtn, _connectBtn, _disconnectBtn, _disconnectAllBtn, _tcpipBtn, _browseAdbBtn, _autoFindBtn;
    private readonly Label _wirelessNote, _tcpipNote, _adbVersionLabel;
    private bool _refreshingList;
    private bool _busy;

    public ConnectPage(MainForm host) : base(host)
    {
        AutoScroll = true;

        var root = Ui.ScrollRoot();

        // ───────── Thẻ 1: thiết bị đang thấy ─────────
        _deviceCard = Ui.Card(206);
        var title1 = Ui.Label("Thiết bị ADB đang thấy", Theme.CardTitle, Theme.Text);
        title1.Location = new Point(20, 14);
        var hint1 = Ui.Note("Chọn một thiết bị để dùng cho các thao tác. Danh sách tự làm mới mỗi 2,5 giây.");
        hint1.Location = new Point(20, 44);
        hint1.Height = 20;

        _deviceList = new DarkListView
        {
            Location = new Point(20, 70),
            Size = new Size(600, 96),
        };
        _deviceList.Columns.Add("Thiết bị", 200);
        _deviceList.Columns.Add("Serial", 200);
        _deviceList.Columns.Add("Trạng thái", 150);
        _deviceList.Columns.Add("Kiểu", 70);
        _deviceList.SelectedIndexChanged += DeviceSelectionChanged;

        _noDevicesLabel = new Label
        {
            Text = "Không có thiết bị nào. Cắm cáp USB hoặc ghép đôi ADB không dây ở dưới.",
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.Input,
            ForeColor = Theme.Muted,
            Font = Theme.Base,
            AutoSize = false,
            Location = _deviceList.Location,
            Size = _deviceList.Size,
            UseMnemonic = false,
        };

        var usbHint = Ui.Label("USB: bật Gỡ lỗi USB → cắm cáp → chọn Cho phép trong hộp thoại hiện trên điện thoại.", Theme.Small, Theme.Muted);
        usbHint.Location = new Point(21, 175);

        _deviceCard.Controls.Add(title1);
        _deviceCard.Controls.Add(hint1);
        _deviceCard.Controls.Add(_deviceList);
        _deviceCard.Controls.Add(_noDevicesLabel);
        _deviceCard.Controls.Add(usbHint);
        _deviceCard.Resize += (_, _) =>
        {
            var width = Math.Max(120, _deviceCard.ClientSize.Width - 40);
            hint1.Width = width;
            _deviceList.Width = width;
            _noDevicesLabel.Bounds = _deviceList.Bounds;
            // Chia cột theo tỉ lệ để bảng cân đối ở mọi độ rộng cửa sổ
            var listWidth = Math.Max(120, _deviceList.ClientSize.Width - 2);
            var col0 = (int)(listWidth * 0.27f);
            var col1 = (int)(listWidth * 0.29f);
            var col2 = (int)(listWidth * 0.20f);
            _deviceList.Columns[0].Width = col0;
            _deviceList.Columns[1].Width = col1;
            _deviceList.Columns[2].Width = col2;
            _deviceList.Columns[3].Width = Math.Max(60, listWidth - col0 - col1 - col2);
        };

        // ───────── Thẻ 2: ADB không dây ─────────
        _wirelessCard = Ui.Card(288);
        var title2 = Ui.Label("Kết nối ADB không dây (Android 11+)", Theme.CardTitle, Theme.Text);
        title2.Location = new Point(20, 14);
        var hint2 = Ui.Note("Trên điện thoại: Cài đặt → Tùy chọn nhà phát triển → Gỡ lỗi không dây. Bật Wi-Fi và để điện thoại cùng mạng với máy tính.");
        hint2.Location = new Point(20, 44);
        hint2.Height = 38;

        var ipCap = Ui.Caption("IP điện thoại");
        ipCap.Location = new Point(20, 92);
        var pairPortCap = Ui.Caption("Cổng ghép đôi");
        pairPortCap.Location = new Point(210, 92);
        var pairCodeCap = Ui.Caption("Mã ghép đôi");
        pairCodeCap.Location = new Point(320, 92);

        _ipBox = Ui.Input(host.Settings.LastPairHost, "192.168.1.5");
        _ipBox.Location = new Point(20, 111);
        _ipBox.Width = 180;
        _pairPortBox = Ui.Input(host.Settings.LastPairPort, "37099");
        _pairPortBox.Location = new Point(210, 111);
        _pairPortBox.Width = 100;
        _pairCodeBox = Ui.Input("", "6 chữ số");
        _pairCodeBox.Location = new Point(320, 111);
        _pairCodeBox.Width = 110;
        _pairCodeBox.MaxLength = 6;
        _pairBtn = Ui.Button("Ghép đôi", ButtonStyle.Secondary, 112);
        _pairBtn.Location = new Point(444, 110);
        _pairBtn.Click += async (_, _) => await PairAsync();

        var connectCap = Ui.Caption("Địa chỉ kết nối (IP:cổng)");
        connectCap.Location = new Point(20, 160);

        _connectBox = Ui.Input(host.Settings.LastConnectEndpoint, "192.168.1.5:37245");
        _connectBox.Location = new Point(20, 180);
        _connectBox.Width = 270;
        _connectBtn = Ui.Button("Kết nối", ButtonStyle.Primary, 92);
        _connectBtn.Location = new Point(300, 179);
        _connectBtn.Click += async (_, _) => await ConnectAsync();
        _disconnectBtn = Ui.Button("Ngắt kết nối", ButtonStyle.Secondary, 114);
        _disconnectBtn.Location = new Point(400, 179);
        _disconnectBtn.Click += async (_, _) => await DisconnectAsync();
        _disconnectAllBtn = Ui.Button("Ngắt tất cả Wi-Fi", ButtonStyle.Secondary, 148);
        _disconnectAllBtn.Location = new Point(522, 179);
        _disconnectAllBtn.Click += async (_, _) => await DisconnectAllAsync();

        _wirelessNote = Ui.Note("");
        _wirelessNote.Location = new Point(20, 228);
        _wirelessNote.Height = 42;

        _wirelessCard.Controls.AddRange(new Control[]
        {
            title2, hint2, ipCap, pairPortCap, pairCodeCap, _ipBox, _pairPortBox, _pairCodeBox, _pairBtn,
            connectCap, _connectBox, _connectBtn, _disconnectBtn, _disconnectAllBtn, _wirelessNote,
        });
        _wirelessCard.Resize += (_, _) =>
        {
            var width = Math.Max(120, _wirelessCard.ClientSize.Width - 40);
            hint2.Width = width;
            _wirelessNote.Width = width;
        };

        // ───────── Thẻ 3: bật ADB qua Wi-Fi nhanh ─────────
        _tcpipCard = Ui.Card(156);
        var title3 = Ui.Label("Bật ADB qua Wi-Fi nhanh (cần cáp USB trước)", Theme.CardTitle, Theme.Text);
        title3.Location = new Point(20, 14);
        var hint3 = Ui.Note("Khi điện thoại đang cắm USB và đã bật Wi-Fi: bật cổng 5555 rồi tự kết nối qua Wi-Fi để có thể rút cáp.");
        hint3.Location = new Point(20, 44);
        hint3.Height = 22;
        var tcpipCap = Ui.Caption("Cổng");
        tcpipCap.Location = new Point(20, 76);
        _tcpipPortBox = Ui.Input("5555", "5555");
        _tcpipPortBox.Location = new Point(20, 95);
        _tcpipPortBox.Width = 80;
        _tcpipPortBox.MaxLength = 5;
        _tcpipBtn = Ui.Button("Bật & kết nối Wi-Fi", ButtonStyle.Primary, 178);
        _tcpipBtn.Location = new Point(112, 94);
        _tcpipBtn.Click += async (_, _) => await EnableTcpipAsync();
        _tcpipNote = Ui.Note("");
        _tcpipNote.Location = new Point(308, 95);
        _tcpipNote.Height = 38;

        _tcpipCard.Controls.AddRange(new Control[] { title3, hint3, tcpipCap, _tcpipPortBox, _tcpipBtn, _tcpipNote });
        _tcpipCard.Resize += (_, _) =>
        {
            var width = Math.Max(120, _tcpipCard.ClientSize.Width - 40);
            hint3.Width = width;
            _tcpipNote.Width = Math.Max(80, _tcpipCard.ClientSize.Width - 308 - 20);
        };

        // ───────── Thẻ 4: adb trên máy tính ─────────
        _adbCard = Ui.Card(182);
        var title4 = Ui.Label("ADB trên máy tính", Theme.CardTitle, Theme.Text);
        title4.Location = new Point(20, 14);
        var adbCap = Ui.Caption("Đường dẫn adb.exe");
        adbCap.Location = new Point(20, 44);
        _adbPathBox = Ui.Input("", "C:\\platform-tools\\adb.exe");
        _adbPathBox.Location = new Point(20, 64);
        _adbPathBox.Width = 400;
        _adbPathBox.ReadOnly = true;
        _browseAdbBtn = Ui.Button("Chọn tệp...", ButtonStyle.Secondary, 102);
        _browseAdbBtn.Location = new Point(440, 63);
        _browseAdbBtn.Click += async (_, _) => await BrowseAdbAsync();
        _autoFindBtn = Ui.Button("Tự động tìm", ButtonStyle.Secondary, 112);
        _autoFindBtn.Location = new Point(550, 63);
        _autoFindBtn.Click += async (_, _) => await AutoFindAdbAsync();

        _adbVersionLabel = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            Location = new Point(20, 106),
            Size = new Size(600, 20),
            UseMnemonic = false,
        };
        var adbHelp = Ui.Label("Chưa có adb? Mở PowerShell và chạy: winget install Google.PlatformTools — hoặc tải Android SDK Platform-Tools, giải nén rồi chọn adb.exe ở trên.", Theme.Small, Theme.Muted);
        adbHelp.Location = new Point(20, 130);
        adbHelp.MaximumSize = new Size(620, 0);

        _adbCard.Controls.AddRange(new Control[] { title4, adbCap, _adbPathBox, _browseAdbBtn, _autoFindBtn, _adbVersionLabel, adbHelp });
        _adbCard.Resize += (_, _) =>
        {
            var width = _adbCard.ClientSize.Width;
            _autoFindBtn.Location = new Point(Math.Max(20, width - 20 - _autoFindBtn.Width), 63);
            _browseAdbBtn.Location = new Point(Math.Max(20, _autoFindBtn.Left - 8 - _browseAdbBtn.Width), 63);
            _adbPathBox.Width = Math.Max(80, _browseAdbBtn.Left - 8 - 20);
            _adbVersionLabel.Width = Math.Max(80, width - 40);
            adbHelp.MaximumSize = new Size(Math.Max(200, width - 40), 0);
        };

        Ui.AddRow(root, _deviceCard);
        Ui.AddRow(root, _wirelessCard);
        Ui.AddRow(root, _tcpipCard);
        Ui.AddRow(root, _adbCard);
        Controls.Add(root);

        Host.AdbChanged += OnAdbChanged;
    }

    // ───────────────────────── Vòng đời trang ─────────────────────────

    public override Task ActivateAsync()
    {
        UpdateAdbInfo();
        RefreshDeviceList();
        return Task.CompletedTask;
    }

    public override void OnDevicesChanged() => RefreshDeviceList();

    public override void OnCurrentDeviceChanged() => RefreshDeviceList();

    private void OnAdbChanged()
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action(OnAdbChanged)); } catch { /* form đang đóng */ }
            return;
        }
        UpdateAdbInfo();
        RefreshDeviceList();
    }

    // ───────────────────────── Danh sách thiết bị ─────────────────────────

    private void RefreshDeviceList()
    {
        if (IsDisposed) return;
        _refreshingList = true;
        try
        {
            _deviceList.BeginUpdate();
            _deviceList.Items.Clear();
            foreach (var device in Host.Devices)
            {
                var item = new ListViewItem(new[]
                {
                    device.DisplayName,
                    device.Serial,
                    device.StateLabel,
                    device.IsWireless ? "Wi-Fi" : "USB",
                })
                {
                    Tag = device.Serial,
                    ForeColor = device.IsOnline ? Theme.Text : Theme.Muted,
                };
                if (device.Serial == Host.DeviceSerial) item.Selected = true;
                _deviceList.Items.Add(item);
            }
            _deviceList.EndUpdate();
        }
        finally
        {
            _refreshingList = false;
        }

        _noDevicesLabel.Visible = _deviceList.Items.Count == 0;
        if (_deviceList.Items.Count == 0)
        {
            _noDevicesLabel.Text = Host.Adb.HasAdb
                ? "Không có thiết bị nào. Cắm cáp USB hoặc ghép đôi ADB không dây ở dưới."
                : "Chưa có adb.exe. Chọn đường dẫn adb.exe ở thẻ “ADB trên máy tính” bên dưới.";
        }
    }

    private void DeviceSelectionChanged(object? sender, EventArgs e)
    {
        if (_refreshingList) return;
        if (_deviceList.SelectedItems.Count == 0) return;
        if (_deviceList.SelectedItems[0].Tag is string serial) Host.SelectDevice(serial);
    }

    // ───────────────────────── ADB không dây ─────────────────────────

    private void ShowWirelessNote(string message, Color color)
    {
        _wirelessNote.Text = message;
        _wirelessNote.ForeColor = color;
    }

    private void ShowOutcome(OperationOutcome outcome)
    {
        ShowWirelessNote(outcome.Message, outcome.Success ? Theme.Success : Theme.Danger);
        Host.SetStatus(outcome.Message, outcome.Success ? StatusKind.Success : StatusKind.Error);
    }

    private void ShowTcpipNote(string message, Color color)
    {
        _tcpipNote.Text = message;
        _tcpipNote.ForeColor = color;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        foreach (var button in new[] { _pairBtn, _connectBtn, _disconnectBtn, _disconnectAllBtn, _tcpipBtn, _browseAdbBtn, _autoFindBtn })
            button.Enabled = !busy;
        Cursor = busy ? Cursors.AppStarting : Cursors.Default;
    }

    private void SavePairFields(string endpoint)
    {
        var colon = endpoint.LastIndexOf(':');
        Host.Settings.LastPairHost = colon > 0 ? endpoint[..colon] : endpoint;
        Host.Settings.LastPairPort = colon > 0 ? endpoint[(colon + 1)..] : "";
        Host.Settings.LastConnectEndpoint = _connectBox.Text.Trim();
        Host.SaveSettings();
    }

    private async Task PairAsync()
    {
        if (_busy || !RequireAdb()) return;

        var hostText = _ipBox.Text.Trim();
        var portText = _pairPortBox.Text.Trim();
        if (portText.Length == 0 && !hostText.Contains(':'))
        {
            ShowWirelessNote("Chưa nhập cổng ghép đôi. Màn hình “Ghép đôi thiết bị bằng mã” hiển thị địa chỉ dạng IP:cổng.", Theme.Danger);
            _pairPortBox.Focus();
            return;
        }
        if (!AdbParsers.TryBuildEndpoint(hostText, portText, 0, out var endpoint, out var error))
        {
            ShowWirelessNote(error, Theme.Danger);
            return;
        }
        var code = _pairCodeBox.Text.Trim();
        if (!Regex.IsMatch(code, @"^\d{6}$"))
        {
            ShowWirelessNote("Mã ghép đôi gồm 6 chữ số, hiển thị trong hộp thoại “Ghép đôi thiết bị bằng mã” trên điện thoại.", Theme.Danger);
            _pairCodeBox.Focus();
            return;
        }

        SavePairFields(endpoint);
        SetBusy(true);
        ShowWirelessNote($"Đang ghép đôi với {endpoint}…", Theme.Muted);
        Host.SetStatus($"Đang ghép đôi với {endpoint}…");
        try
        {
            var result = await Host.Adb.PairAsync(endpoint, code);
            if (result.Canceled || result.TimedOut)
            {
                ShowOutcome(new OperationOutcome(false, result.FailMessage));
                return;
            }
            var outcome = AdbParsers.InterpretPair(result.Combined, result.ExitCode);
            if (outcome.Success)
            {
                var hostOnly = endpoint[..endpoint.LastIndexOf(':')];
                _pairCodeBox.Text = "";
                _connectBox.Text = hostOnly + ":";
                _connectBox.Focus();
                _connectBox.SelectionStart = _connectBox.TextLength;
                ShowWirelessNote("Ghép đôi thành công! Giờ nhập cổng kết nối hiển thị ở màn hình “Gỡ lỗi không dây” (khác cổng ghép đôi) rồi bấm Kết nối.", Theme.Success);
                Host.SetStatus("Ghép đôi thành công. Nhập cổng kết nối rồi bấm Kết nối.", StatusKind.Success);
                Host.Settings.LastConnectEndpoint = _connectBox.Text;
                Host.SaveSettings();
            }
            else
            {
                ShowOutcome(outcome);
            }
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ConnectAsync()
    {
        if (_busy || !RequireAdb()) return;

        var text = _connectBox.Text.Trim();
        if (text.Length == 0)
        {
            ShowWirelessNote("Nhập địa chỉ dạng IP:cổng, ví dụ 192.168.1.5:37245 (xem ở màn hình “Gỡ lỗi không dây”).", Theme.Danger);
            _connectBox.Focus();
            return;
        }
        if (text.EndsWith(':') || !text.Contains(':'))
        {
            ShowWirelessNote("Cần nhập đủ IP:cổng kết nối, ví dụ 192.168.1.5:37245. Cổng kết nối nằm ở màn hình “Gỡ lỗi không dây”, khác cổng ghép đôi.", Theme.Danger);
            _connectBox.Focus();
            return;
        }
        if (!AdbParsers.TryBuildEndpoint(text, null, 5555, out var endpoint, out var error))
        {
            ShowWirelessNote(error, Theme.Danger);
            return;
        }

        Host.Settings.LastConnectEndpoint = endpoint;
        Host.SaveSettings();

        SetBusy(true);
        ShowWirelessNote($"Đang kết nối tới {endpoint}…", Theme.Muted);
        Host.SetStatus($"Đang kết nối tới {endpoint}…");
        OperationOutcome outcome;
        try
        {
            var result = await Host.Adb.ConnectAsync(endpoint);
            outcome = result.Canceled || result.TimedOut
                ? new OperationOutcome(false, result.FailMessage)
                : AdbParsers.InterpretConnect(result.Combined, result.ExitCode);

            if (outcome.Success)
            {
                await Task.Delay(450);
                await Host.RefreshDevicesAsync(false);
                Host.SelectDevice(endpoint);
            }
        }
        finally
        {
            SetBusy(false);
        }
        ShowOutcome(outcome);
    }

    private async Task DisconnectAsync()
    {
        if (_busy || !RequireAdb()) return;

        string? endpoint = null;
        var text = _connectBox.Text.Trim();
        if (text.Length > 0 && text.Contains(':') && !text.EndsWith(':') &&
            AdbParsers.TryBuildEndpoint(text, null, 5555, out var parsed, out _))
        {
            endpoint = parsed;
        }
        if (endpoint is null && Host.CurrentDevice is { IsWireless: true } wireless) endpoint = wireless.Serial;
        if (endpoint is null)
        {
            ShowWirelessNote("Nhập địa chỉ IP:cổng cần ngắt hoặc chọn một thiết bị không dây trong danh sách.", Theme.Danger);
            return;
        }

        SetBusy(true);
        ShowWirelessNote($"Đang ngắt {endpoint}…", Theme.Muted);
        try
        {
            var result = await Host.Adb.DisconnectAsync(endpoint);
            await Task.Delay(250);
            await Host.RefreshDevicesAsync(false);
            if (result.Success)
                ShowOutcome(new OperationOutcome(true, $"Đã ngắt kết nối không dây {endpoint}."));
            else
                ShowOutcome(new OperationOutcome(false, "Không ngắt được: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 140)));
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task DisconnectAllAsync()
    {
        if (_busy || !RequireAdb()) return;
        var wireless = Host.Devices.Where(d => d.IsWireless).Select(d => d.Serial).ToList();
        if (wireless.Count == 0)
        {
            ShowWirelessNote("Không có thiết bị không dây nào đang kết nối.", Theme.Muted);
            return;
        }

        SetBusy(true);
        ShowWirelessNote($"Đang ngắt {wireless.Count} kết nối không dây…", Theme.Muted);
        try
        {
            foreach (var serial in wireless) await Host.Adb.DisconnectAsync(serial);
            await Task.Delay(250);
            await Host.RefreshDevicesAsync(false);
            ShowOutcome(new OperationOutcome(true, $"Đã ngắt {wireless.Count} kết nối không dây."));
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task<string> GetWifiIpAsync(string serial)
    {
        var result = await Host.Adb.ShellAsync(serial, "ip -f inet addr show wlan0", 8000, log: false);
        var ip = AdbParsers.ParseWifiIp(result.StdOut);
        if (ip.Length > 0) return ip;
        var route = await Host.Adb.ShellAsync(serial, "ip route", 8000, log: false);
        return AdbParsers.ParseWifiIpFromRoute(route.StdOut);
    }

    private async Task EnableTcpipAsync()
    {
        if (_busy || !RequireAdb()) return;
        if (!RequireOnlineDevice(out var serial))
        {
            ShowTcpipNote("Cần một thiết bị đang kết nối USB và trực tuyến.", Theme.Danger);
            return;
        }
        if (Host.CurrentDevice is { IsWireless: true })
        {
            ShowTcpipNote("Thiết bị đang chọn kết nối qua Wi-Fi. Hãy cắm cáp USB và chọn thiết bị USB trong danh sách.", Theme.Danger);
            return;
        }

        var portText = _tcpipPortBox.Text.Trim();
        if (portText.Length == 0) portText = "5555";
        if (!int.TryParse(portText, out var port) || port < 1 || port > 65535)
        {
            ShowTcpipNote("Cổng phải là số từ 1 đến 65535 (mặc định 5555).", Theme.Danger);
            return;
        }

        SetBusy(true);
        try
        {
            ShowTcpipNote("Đang lấy địa chỉ IP Wi-Fi của điện thoại…", Theme.Muted);
            Host.SetStatus("Đang chuẩn bị bật ADB qua Wi-Fi…");
            var ip = await GetWifiIpAsync(serial);
            if (ip.Length == 0)
            {
                ShowTcpipNote("Không lấy được IP Wi-Fi. Kiểm tra điện thoại đã bật Wi-Fi và kết nối mạng chưa.", Theme.Danger);
                Host.SetStatus("Không lấy được IP Wi-Fi của điện thoại.", StatusKind.Warning);
                return;
            }

            ShowTcpipNote($"Đang bật cổng {port} trên {serial}…", Theme.Muted);
            var tcpip = await Host.Adb.TcpipAsync(serial, port);
            if (!tcpip.Success)
            {
                var message = "Không bật được cổng " + port + ": " + AdbParsers.Truncate(tcpip.FailMessage.Replace('\n', ' '), 140);
                ShowTcpipNote(message, Theme.Danger);
                Host.SetStatus(message, StatusKind.Error);
                return;
            }

            await Task.Delay(1500);
            var endpoint = $"{ip}:{port}";
            ShowTcpipNote($"Đang kết nối tới {endpoint}…", Theme.Muted);
            var connect = await Host.Adb.ConnectAsync(endpoint);
            var outcome = connect.Canceled || connect.TimedOut
                ? new OperationOutcome(false, connect.FailMessage)
                : AdbParsers.InterpretConnect(connect.Combined, connect.ExitCode);

            if (!outcome.Success)
            {
                ShowTcpipNote(outcome.Message, Theme.Danger);
                Host.SetStatus(outcome.Message, StatusKind.Error);
                return;
            }

            await Task.Delay(450);
            await Host.RefreshDevicesAsync(false);
            Host.SelectDevice(endpoint);
            _connectBox.Text = endpoint;
            Host.Settings.LastConnectEndpoint = endpoint;
            Host.SaveSettings();

            var success = $"Đã bật ADB qua Wi-Fi tại {endpoint}. Có thể rút cáp USB.";
            ShowTcpipNote(success, Theme.Success);
            ShowWirelessNote(success, Theme.Success);
            Host.SetStatus(success, StatusKind.Success);
        }
        finally
        {
            SetBusy(false);
        }
    }

    // ───────────────────────── Cấu hình adb.exe ─────────────────────────

    private void UpdateAdbInfo()
    {
        _adbPathBox.Text = Host.Adb.HasAdb ? Host.Adb.AdbPath : "";
        if (!Host.Adb.HasAdb)
        {
            _adbVersionLabel.Text = "Chưa tìm thấy adb.exe. Hãy chọn tệp adb.exe hoặc bấm “Tự động tìm”.";
            _adbVersionLabel.ForeColor = Theme.Danger;
        }
        else if (Host.AdbVersionSummary.StartsWith("Lỗi", StringComparison.Ordinal))
        {
            _adbVersionLabel.Text = Host.AdbVersionSummary;
            _adbVersionLabel.ForeColor = Theme.Danger;
        }
        else if (Host.AdbVersionSummary.Length > 0)
        {
            _adbVersionLabel.Text = "Phiên bản: " + Host.AdbVersionSummary;
            _adbVersionLabel.ForeColor = Theme.Success;
        }
        else
        {
            _adbVersionLabel.Text = "Đang kiểm tra phiên bản adb…";
            _adbVersionLabel.ForeColor = Theme.Muted;
        }
    }

    private async Task BrowseAdbAsync()
    {
        if (_busy) return;
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn adb.exe",
            Filter = "adb.exe|adb.exe|Tệp thực thi (*.exe)|*.exe|Tất cả tệp (*.*)|*.*",
            CheckFileExists = true,
        };
        if (Host.Adb.HasAdb)
        {
            try { dialog.InitialDirectory = Path.GetDirectoryName(Host.Adb.AdbPath); } catch { /* bỏ qua */ }
        }
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await ApplyAdbPathAsync(dialog.FileName);
    }

    private async Task AutoFindAdbAsync()
    {
        if (_busy) return;
        var found = AdbLocator.Find();
        if (found is null)
        {
            _adbVersionLabel.Text = "Không tìm thấy adb.exe trên máy. Hãy cài Android SDK Platform-Tools hoặc chọn tệp thủ công.";
            _adbVersionLabel.ForeColor = Theme.Danger;
            Host.SetStatus("Không tìm thấy adb.exe trên máy.", StatusKind.Error);
            return;
        }
        await ApplyAdbPathAsync(found);
    }

    private async Task ApplyAdbPathAsync(string path)
    {
        if (_busy) return;
        SetBusy(true);
        try
        {
            var ok = await Host.ChangeAdbPathAsync(path);
            if (ok) Host.SetStatus("Đã cập nhật adb.exe.", StatusKind.Success);
            else Host.SetStatus("adb.exe đã chọn không chạy được — kiểm tra lại tệp.", StatusKind.Error);
        }
        finally
        {
            SetBusy(false);
            UpdateAdbInfo();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Host.AdbChanged -= OnAdbChanged;
        base.Dispose(disposing);
    }
}
