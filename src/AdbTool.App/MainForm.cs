using System.Runtime.InteropServices;
using AdbTool.App.Pages;
using AdbTool.Core;

namespace AdbTool.App;

internal enum StatusKind
{
    Info,
    Success,
    Warning,
    Error,
}

internal sealed class MainForm : Form
{
    private const int PollIntervalMs = 2500;

    public AdbClient Adb { get; }
    public AppSettings Settings { get; }
    public string AdbVersionSummary { get; private set; } = "";
    public IReadOnlyList<AdbDevice> Devices => _devices;
    public AdbDevice? CurrentDevice => _current;
    public string? DeviceSerial => _current?.Serial;
    public bool HasOnlineDevice => _current is { IsOnline: true };
    public IReadOnlyList<string> LogLines => _logBuffer;

    public event Action<string>? LogAdded;
    public event Action? LogCleared;
    public event Action? AdbChanged;

    private readonly string? _initialPageKey;
    private readonly List<AdbDevice> _devices = new();
    private AdbDevice? _current;
    private readonly List<string> _logBuffer = new();
    private readonly List<PageBase> _pages = new();
    private readonly Dictionary<Type, NavButton> _navButtons = new();
    private readonly ToolTip _tooltip = new();
    private readonly System.Windows.Forms.Timer _pollTimer = new() { Interval = PollIntervalMs };
    private bool _polling;
    private bool _started;

    private Panel _headerPanel = null!;
    private Panel _statusPanel = null!;
    private Panel _contentHost = null!;
    private Label _headerTitle = null!;
    private EllipsisLabel _headerSubtitle = null!;
    private RoundedButton _deviceButton = null!;
    private RoundedButton _refreshButton = null!;
    private ContextMenuStrip _deviceMenu = null!;
    private Label _statusDot = null!;
    private EllipsisLabel _statusText = null!;
    private EllipsisLabel _adbPathLabel = null!;
    private string _statusMessage = "Đang khởi động…";

    public MainForm(string? initialPageKey = null)
    {
        _initialPageKey = initialPageKey;

        Settings = AppSettings.Load();
        Adb = new AdbClient(AdbLocator.Find(Settings.AdbPath));
        Adb.CommandLogged += OnAdbCommand;

        Text = "ADB Tool — Quản lý điện thoại Android";
        Font = Theme.Base;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        ClientSize = new Size(1280, 820);
        MinimumSize = new Size(1000, 660);
        DoubleBuffered = true;
        var icon = AppIcon.Create();
        if (icon is not null) Icon = icon;

        BuildUi();

        _pollTimer.Tick += async (_, _) =>
        {
            if (_started) await PollDevicesAsync(false);
        };

        ShowPage(ResolvePage(_initialPageKey) ?? typeof(OverviewPage));
    }

    // ───────────────────────── Dựng giao diện ─────────────────────────

    private void BuildUi()
    {
        SuspendLayout();

        _headerPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0) };
        _statusPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0) };
        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0) };

        BuildHeader();
        BuildStatusBar();
        CreatePages();

        var mainGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 74f));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
        mainGrid.Controls.Add(_headerPanel, 0, 0);
        mainGrid.Controls.Add(_contentHost, 0, 1);
        mainGrid.Controls.Add(_statusPanel, 0, 2);

        var main = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            Padding = new Padding(26, 14, 26, 0),
            Margin = new Padding(0),
        };
        main.Controls.Add(mainGrid);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 228f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(main, 1, 0);
        Controls.Add(root);

        ResumeLayout(true);
    }

    private Panel BuildSidebar()
    {
        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, Margin = new Padding(0) };
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Theme.Sidebar,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 1f));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 96f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));

        var brand = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, Margin = new Padding(0) };
        var title = new Label
        {
            Text = "ADB Tool",
            Font = Theme.AppTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Sidebar,
            AutoSize = true,
            Location = new Point(20, 24),
            UseMnemonic = false,
        };
        var sub = new Label
        {
            Text = "Quản lý điện thoại Android",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            BackColor = Theme.Sidebar,
            AutoSize = true,
            Location = new Point(21, 58),
            UseMnemonic = false,
        };
        brand.Controls.Add(title);
        brand.Controls.Add(sub);

        var footer = new Label
        {
            Text = "v1.0 · adb USB & Wi-Fi",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            BackColor = Theme.Sidebar,
            UseMnemonic = false,
            Margin = new Padding(0),
        };

        var nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Sidebar,
            Padding = new Padding(12, 4, 12, 4),
            Margin = new Padding(0),
        };

        var items = new (Type Type, string Text)[]
        {
            (typeof(OverviewPage), "Tổng quan"),
            (typeof(ConnectPage), "Kết nối"),
            (typeof(InstallPage), "Cài ứng dụng"),
            (typeof(ScreenshotPage), "Chụp màn hình"),
            (typeof(FilesPage), "Chuyển tệp"),
            (typeof(ShellPage), "Lệnh shell"),
            (typeof(LogPage), "Nhật ký"),
        };
        foreach (var (type, text) in items)
        {
            var pageType = type;
            var button = new NavButton(text);
            button.Click += (_, _) => ShowPage(pageType);
            _navButtons[pageType] = button;
            nav.Controls.Add(button);
        }

        var separator = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BorderSoft, Margin = new Padding(0) };

        grid.Controls.Add(brand, 0, 0);
        grid.Controls.Add(nav, 0, 1);
        grid.Controls.Add(footer, 0, 2);
        grid.Controls.Add(separator, 1, 0);
        grid.SetRowSpan(separator, 3);
        sidebar.Controls.Add(grid);
        return sidebar;
    }

    private void BuildHeader()
    {
        _headerTitle = Ui.Label("Tổng quan", Theme.PageTitle, Theme.Text);
        _headerTitle.Location = new Point(0, 2);

        _headerSubtitle = new EllipsisLabel
        {
            Font = Theme.Base,
            ForeColor = Theme.Muted,
            BackColor = Theme.Bg,
            Text = "",
            TextAlign = ContentAlignment.MiddleLeft,
        };
        _headerSubtitle.SetBounds(1, 42, 300, 22);

        _deviceButton = Ui.Button("Chưa có thiết bị", ButtonStyle.Secondary, 240);
        _deviceButton.Height = 36;
        _deviceButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _deviceButton.Click += (_, _) =>
        {
            BuildDeviceMenu();
            _deviceMenu.Show(_deviceButton, new Point(0, _deviceButton.Height + 4));
        };

        _refreshButton = Ui.Button("Làm mới", ButtonStyle.Secondary, 92);
        _refreshButton.Height = 36;
        _refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _refreshButton.Click += async (_, _) => await RefreshDevicesAsync(true);

        _deviceMenu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            BackColor = Theme.Card,
            ForeColor = Theme.Text,
            Font = Theme.Base,
            ShowImageMargin = false,
            Padding = new Padding(4),
        };

        _headerPanel.Controls.Add(_headerTitle);
        _headerPanel.Controls.Add(_headerSubtitle);
        _headerPanel.Controls.Add(_deviceButton);
        _headerPanel.Controls.Add(_refreshButton);
        _headerPanel.Resize += (_, _) => LayoutHeader();
        LayoutHeader();
    }

    private void LayoutHeader()
    {
        _refreshButton.Location = new Point(Math.Max(0, _headerPanel.Width - _refreshButton.Width), 20);
        _deviceButton.Location = new Point(Math.Max(0, _refreshButton.Left - 8 - _deviceButton.Width), 20);
        _headerSubtitle.SetBounds(1, 42, Math.Max(60, _deviceButton.Left - 14), 22);
    }

    private void BuildStatusBar()
    {
        _statusPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderSoft);
            e.Graphics.DrawLine(pen, 0, 0, _statusPanel.Width, 0);
        };

        _statusDot = new Label
        {
            Text = "●",
            Font = new Font("Segoe UI", 10f),
            ForeColor = Theme.Accent,
            BackColor = Theme.Bg,
            AutoSize = true,
            UseMnemonic = false,
        };
        _statusText = new EllipsisLabel
        {
            Font = Theme.Base,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = _statusMessage,
        };
        _adbPathLabel = new EllipsisLabel
        {
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            BackColor = Theme.Bg,
            TextAlign = ContentAlignment.MiddleRight,
            Text = "adb: —",
        };

        _statusPanel.Controls.Add(_statusDot);
        _statusPanel.Controls.Add(_statusText);
        _statusPanel.Controls.Add(_adbPathLabel);
        _statusPanel.Resize += (_, _) => LayoutStatusBar();
        LayoutStatusBar();
    }

    private void LayoutStatusBar()
    {
        var height = _statusPanel.Height;
        var adbWidth = Math.Min(340, Math.Max(0, _statusPanel.Width / 2));
        _adbPathLabel.SetBounds(_statusPanel.Width - adbWidth, 0, adbWidth, height);
        _statusDot.Location = new Point(2, Math.Max(0, (height - _statusDot.PreferredHeight) / 2 + 1));
        var left = _statusDot.Right + 4;
        _statusText.SetBounds(left, 0, Math.Max(40, _adbPathLabel.Left - 12 - left), height);
    }

    private void CreatePages()
    {
        PageBase[] pages =
        {
            new OverviewPage(this),
            new ConnectPage(this),
            new InstallPage(this),
            new ScreenshotPage(this),
            new FilesPage(this),
            new ShellPage(this),
            new LogPage(this),
        };
        foreach (var page in pages)
        {
            _pages.Add(page);
            _contentHost.Controls.Add(page);
        }
    }

    private static Type? ResolvePage(string? key) => key?.Trim().ToLowerInvariant() switch
    {
        "overview" => typeof(OverviewPage),
        "connect" => typeof(ConnectPage),
        "install" => typeof(InstallPage),
        "screenshot" => typeof(ScreenshotPage),
        "files" => typeof(FilesPage),
        "shell" => typeof(ShellPage),
        "log" => typeof(LogPage),
        _ => null,
    };

    // ───────────────────────── Vòng đời form ─────────────────────────

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            var value = 1;
            DwmSetWindowAttribute(Handle, 20, ref value, sizeof(int));
            DwmSetWindowAttribute(Handle, 19, ref value, sizeof(int));
        }
        catch
        {
            // Windows cũ không hỗ trợ thanh tiêu đề tối — bỏ qua
        }
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_started) return;
        _started = true;
        try
        {
            await InitializeAdbAsync();
        }
        catch (Exception ex)
        {
            Log("Lỗi khởi động: " + ex.Message);
            SetStatus("Lỗi khởi động: " + ex.Message, StatusKind.Error);
        }
        if (!IsDisposed) _pollTimer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _pollTimer.Stop();
        SaveSettings();
        _tooltip.Dispose();
        base.OnFormClosed(e);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // ───────────────────────── ADB & thiết bị ─────────────────────────

    private async Task InitializeAdbAsync()
    {
        UpdateAdbLabel();
        if (Adb.HasAdb)
        {
            var ok = await RefreshAdbVersionAsync();
            if (ok)
            {
                Log($"Đã tìm thấy adb: {Adb.AdbPath} ({AdbVersionSummary})");
                SetStatus("Sẵn sàng — cắm điện thoại qua USB hoặc kết nối ADB không dây.", StatusKind.Info);
            }
            else
            {
                Log($"Không chạy được adb tại {Adb.AdbPath}: {AdbVersionSummary}");
                SetStatus("adb.exe không chạy được — kiểm tra lại đường dẫn trong mục Kết nối.", StatusKind.Error);
            }
        }
        else
        {
            Log("Chưa tìm thấy adb.exe. Vào mục Kết nối để chọn đường dẫn adb.exe hoặc cài Android SDK Platform-Tools.");
            SetStatus("Chưa tìm thấy adb.exe — vào mục Kết nối để chọn đường dẫn.", StatusKind.Error);
        }
        AdbChanged?.Invoke();
        await PollDevicesAsync(false);
    }

    /// <summary>Đọc dòng phiên bản adb; trả về false nếu không chạy được.</summary>
    private async Task<bool> RefreshAdbVersionAsync()
    {
        AdbVersionSummary = "";
        if (!Adb.HasAdb) return false;
        var result = await Adb.VersionAsync();
        if (!result.Success)
        {
            AdbVersionSummary = "Lỗi: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 140);
            return false;
        }
        var lines = result.Combined.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        AdbVersionSummary = string.Join(" · ", lines.Take(2));
        return true;
    }

    /// <summary>Đổi đường dẫn adb.exe, lưu thiết lập và kiểm tra phiên bản.</summary>
    public async Task<bool> ChangeAdbPathAsync(string? newPath)
    {
        var cleaned = string.IsNullOrWhiteSpace(newPath) ? "" : newPath.Trim().Trim('"');
        Adb.AdbPath = cleaned;
        Settings.AdbPath = cleaned.Length == 0 ? null : cleaned;
        SaveSettings();

        var ok = await RefreshAdbVersionAsync();
        if (cleaned.Length == 0 || !Adb.HasAdb)
            Log("Không tìm thấy adb.exe tại đường dẫn đã chọn.");
        else if (ok)
            Log($"Đã dùng adb: {Adb.AdbPath} ({AdbVersionSummary})");
        else
            Log($"adb tại {Adb.AdbPath} không chạy được: {AdbVersionSummary}");

        UpdateAdbLabel();
        AdbChanged?.Invoke();
        await PollDevicesAsync(false);
        return ok;
    }

    private void UpdateAdbLabel()
    {
        _adbPathLabel.Text = Adb.HasAdb ? "adb: " + Adb.AdbPath : "Chưa tìm thấy adb.exe";
        _tooltip.SetToolTip(_adbPathLabel, Adb.HasAdb ? "adb.exe: " + Adb.AdbPath : "Chưa tìm thấy adb.exe");
    }

    private async Task PollDevicesAsync(bool manual)
    {
        if (_polling) return;
        if (!Adb.HasAdb)
        {
            if (manual) SetStatus("Chưa tìm thấy adb.exe — vào mục Kết nối để chọn đường dẫn.", StatusKind.Error);
            return;
        }

        _polling = true;
        try
        {
            var result = await Adb.DevicesAsync();
            if (!result.Success)
            {
                if (manual) SetStatus("Không chạy được adb: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 120), StatusKind.Error);
                return;
            }
            ApplyDevices(AdbParsers.ParseDevices(result.StdOut), manual);
        }
        catch (Exception ex)
        {
            Log("Lỗi khi làm mới thiết bị: " + ex.Message);
        }
        finally
        {
            _polling = false;
        }
    }

    private static bool SameDevices(List<AdbDevice> a, List<AdbDevice> b)
    {
        if (a.Count != b.Count) return false;
        var sortedA = a.OrderBy(d => d.Serial, StringComparer.Ordinal).ToList();
        var sortedB = b.OrderBy(d => d.Serial, StringComparer.Ordinal).ToList();
        for (var i = 0; i < sortedA.Count; i++)
        {
            if (sortedA[i].Serial != sortedB[i].Serial ||
                sortedA[i].State != sortedB[i].State ||
                sortedA[i].Model != sortedB[i].Model)
                return false;
        }
        return true;
    }

    private void ApplyDevices(List<AdbDevice> found, bool manual)
    {
        if (!SameDevices(_devices, found))
        {
            var previous = _current;
            var oldDevices = _devices.ToList();
            var oldSerials = oldDevices.Select(d => d.Serial).ToHashSet();
            var newSerials = found.Select(d => d.Serial).ToHashSet();

            _devices.Clear();
            _devices.AddRange(found);

            foreach (var device in found.Where(d => !oldSerials.Contains(d.Serial)))
                Log($"Thiết bị kết nối: {device.DisplayName} ({device.Serial}) — {device.StateLabel}");
            foreach (var device in oldDevices.Where(d => !newSerials.Contains(d.Serial)))
                Log($"Thiết bị ngắt: {device.DisplayName} ({device.Serial})");

            AdbDevice? next = null;
            if (previous is not null) next = _devices.FirstOrDefault(d => d.Serial == previous.Serial);
            next ??= _devices.FirstOrDefault(d => d.IsOnline) ?? _devices.FirstOrDefault();
            _current = next;

            if (previous?.Serial != _current?.Serial)
            {
                if (_current is not null) Log($"Đang chọn thiết bị: {_current.DisplayName} ({_current.Serial})");
                else if (previous is not null) Log("Không còn thiết bị nào được chọn.");
            }

            UpdateDeviceButton();
            foreach (var page in _pages) page.OnDevicesChanged();
            if (previous?.Serial != _current?.Serial || previous?.State != _current?.State)
                foreach (var page in _pages) page.OnCurrentDeviceChanged();
        }

        if (manual)
        {
            SetStatus(
                _devices.Count == 0
                    ? "Không tìm thấy thiết bị nào. Kiểm tra cáp USB và bật Gỡ lỗi USB trên điện thoại."
                    : $"Đã làm mới: {_devices.Count} thiết bị.",
                _devices.Count == 0 ? StatusKind.Warning : StatusKind.Success);
        }
    }

    /// <summary>Chọn thiết bị đang hoạt động theo serial.</summary>
    public bool SelectDevice(string serial)
    {
        var device = _devices.FirstOrDefault(d => d.Serial == serial);
        if (device is null) return false;
        if (_current?.Serial == serial) return true;
        _current = device;
        UpdateDeviceButton();
        Log($"Đang chọn thiết bị: {device.DisplayName} ({device.Serial})");
        foreach (var page in _pages) page.OnCurrentDeviceChanged();
        return true;
    }

    /// <summary>Làm mới danh sách thiết bị; nếu manual thì tải lại cả trang đang mở và báo trạng thái.</summary>
    public async Task RefreshDevicesAsync(bool manual = true)
    {
        await PollDevicesAsync(manual);
        if (manual && _pages.FirstOrDefault(p => p.Visible) is { } page)
            await page.ActivateAsync();
    }

    private void UpdateDeviceButton()
    {
        if (!Adb.HasAdb) _deviceButton.Text = "Chưa có adb";
        else if (_current is null) _deviceButton.Text = "Chưa có thiết bị";
        else _deviceButton.Text = $"{_current.DisplayName} · {_current.StateLabel}";
        _tooltip.SetToolTip(_deviceButton,
            _current is null ? "Bấm để chọn thiết bị" : $"{_current.DisplayName} — {_current.StateLabel} ({_current.Serial})");
        _deviceButton.Invalidate();
    }

    private void BuildDeviceMenu()
    {
        _deviceMenu.Items.Clear();
        if (_devices.Count == 0)
        {
            _deviceMenu.Items.Add(new ToolStripMenuItem("Không có thiết bị nào — cắm cáp USB hoặc kết nối Wi-Fi")
            {
                Enabled = false,
                ForeColor = Theme.Muted,
            });
        }
        else
        {
            foreach (var device in _devices)
            {
                var active = device.Serial == _current?.Serial;
                var item = new ToolStripMenuItem($"{(active ? "● " : "   ")}{device.DisplayName} — {device.StateLabel}  ({device.Serial})")
                {
                    ForeColor = device.IsOnline ? Theme.Text : Theme.Muted,
                    Font = active ? Theme.Bold : Theme.Base,
                };
                var serial = device.Serial;
                item.Click += (_, _) => SelectDevice(serial);
                _deviceMenu.Items.Add(item);
            }
        }
        _deviceMenu.Items.Add(new ToolStripSeparator());
        var refresh = new ToolStripMenuItem("Làm mới danh sách thiết bị") { ForeColor = Theme.Text };
        refresh.Click += async (_, _) => await RefreshDevicesAsync(true);
        _deviceMenu.Items.Add(refresh);
    }

    // ───────────────────────── Điều hướng ─────────────────────────

    /// <summary>Chuyển sang trang nội dung theo kiểu trang.</summary>
    public void ShowPage(Type pageType)
    {
        PageBase? target = null;
        foreach (var page in _pages)
        {
            var visible = page.GetType() == pageType;
            page.Visible = visible;
            if (visible) target = page;
        }
        foreach (var (type, button) in _navButtons)
        {
            var active = type == pageType;
            if (button.Active == active) continue;
            button.Active = active;
            button.Invalidate();
        }
        if (target is null) return;
        target.BringToFront();
        _headerTitle.Text = target.Title;
        _headerSubtitle.Text = target.Subtitle;
        _ = SafeActivateAsync(target);
    }

    private static async Task SafeActivateAsync(PageBase page)
    {
        try
        {
            await page.ActivateAsync();
        }
        catch
        {
            // Trang tự xử lý lỗi; tránh exception không được quan sát
        }
    }

    // ───────────────────────── Nhật ký & trạng thái ─────────────────────────

    public void Log(string message)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(Log), message); } catch { /* form đang đóng */ }
            return;
        }
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        _logBuffer.Add(line);
        if (_logBuffer.Count > 3000) _logBuffer.RemoveRange(0, 500);
        LogAdded?.Invoke(line);
    }

    public void ClearLog()
    {
        _logBuffer.Clear();
        LogCleared?.Invoke();
    }

    private void OnAdbCommand(string commandText, AdbResult result)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append("$ ").Append(commandText);
        var output = result.Combined;
        if (output.Length > 0)
        {
            foreach (var raw in output.Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.Length == 0) continue;
                builder.Append("\n    ").Append(line);
            }
        }
        if (!result.Success && output.Length == 0)
            builder.Append("\n    ").Append(result.FailMessage);
        Log(AdbParsers.Truncate(builder.ToString(), 4000));
    }

    public void SetStatus(string message, StatusKind kind = StatusKind.Info)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string, StatusKind>(SetStatus), message, kind); } catch { /* form đang đóng */ }
            return;
        }
        _statusMessage = message;
        _statusText.Text = message;
        _statusDot.ForeColor = kind switch
        {
            StatusKind.Success => Theme.Success,
            StatusKind.Warning => Theme.Warning,
            StatusKind.Error => Theme.Danger,
            _ => Theme.Accent,
        };
        // Cập nhật tooltip của thanh trạng thái để đọc được thông báo dài
        _statusText.Parent?.Invalidate();
    }

    public void SaveSettings()
    {
        if (!Settings.TrySave())
            Log("Không lưu được tệp thiết lập (kiểm tra quyền ghi thư mục %APPDATA%\\AdbTool).");
    }
}
