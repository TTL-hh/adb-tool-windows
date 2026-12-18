using AdbTool.Core;

namespace AdbTool.App.Pages;

/// <summary>Trang chạy lệnh `adb shell` tương tác kèm các lệnh nhanh.</summary>
internal sealed class ShellPage : PageBase
{
    public override string Title => "Lệnh shell";
    public override string Subtitle => "Chạy lệnh adb shell trên thiết bị đang chọn";

    private readonly RichTextBox _output;
    private readonly TextBox _input;
    private readonly RoundedButton _runBtn, _stopBtn, _clearBtn;
    private readonly Panel _inputBar;
    private readonly List<string> _history = new();
    private int _historyIndex;
    private CancellationTokenSource? _runCts;
    private bool _running;

    public ShellPage(MainForm host) : base(host)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 2),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));

        // ───────── Hàng lệnh nhanh ─────────
        var chips = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Theme.Bg,
            Margin = new Padding(0, 0, 0, 4),
            Padding = new Padding(0),
        };

        foreach (var (text, command) in new (string Text, string Command)[]
                 {
                     ("Pin", "dumpsys battery"),
                     ("Bộ nhớ (df -h)", "df -h"),
                     ("Ứng dụng bên thứ 3", "pm list packages -3"),
                     ("Độ phân giải", "wm size"),
                     ("Phiên bản Android", "getprop ro.build.version.release"),
                     ("Hãng & model", "getprop ro.product.manufacturer; getprop ro.product.model"),
                     ("IP Wi-Fi", "ip -f inet addr show wlan0"),
                 })
        {
            var chip = Ui.Chip(text);
            var cmd = command;
            chip.Click += async (_, _) => await RunFromChipAsync(cmd, "");
            chips.Controls.Add(chip);
        }

        foreach (var (text, command, label) in new (string Text, string Command, string Label)[]
                 {
                     ("Khởi động lại", "reboot", "Khởi động lại thiết bị"),
                     ("Vào Recovery", "reboot recovery", "Khởi động lại vào chế độ Recovery"),
                     ("Vào Bootloader", "reboot bootloader", "Khởi động lại vào Bootloader"),
                 })
        {
            var chip = Ui.Chip(text, danger: true);
            var cmd = command;
            var confirmText = label;
            chip.Click += (_, _) =>
            {
                if (_running || !RequireAdb() || !RequireOnlineDevice(out _)) return;
                var deviceName = Host.CurrentDevice?.DisplayName ?? "thiết bị";
                Ui.ConfirmAndRun(this, confirmText, $"{confirmText} “{deviceName}”?\nThiết bị sẽ mất kết nối tạm thời.", () => _ = RunFromChipAsync(cmd, confirmText));
            };
            chips.Controls.Add(chip);
        }

        // ───────── Khung kết quả ─────────
        var outputCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Console,
            BorderColor = Theme.BorderSoft,
            CornerRadius = 12,
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 0, 10),
        };
        _output = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Console,
            ForeColor = Theme.Text,
            Font = Theme.Mono,
            DetectUrls = false,
            WordWrap = false,
            ScrollBars = RichTextBoxScrollBars.Both,
            HideSelection = false,
            TabStop = false,
        };
        outputCard.Controls.Add(_output);

        // ───────── Thanh nhập lệnh ─────────
        _inputBar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0) };
        var prompt = new Label
        {
            Text = "$ adb shell",
            Font = Theme.Mono,
            ForeColor = Theme.Accent,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(2, 17),
            UseMnemonic = false,
        };
        _input = new TextBox
        {
            Location = new Point(108, 9),
            Size = new Size(300, 32),
            Font = Theme.Mono,
            BackColor = Theme.Input,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            AutoSize = false,
            PlaceholderText = "Nhập lệnh shell rồi nhấn Enter (ví dụ: getprop ro.product.model)",
        };
        _input.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                var command = _input.Text;
                _input.Text = "";
                await RunCommandAsync(command);
            }
            else if (e.KeyCode == Keys.Up)
            {
                e.SuppressKeyPress = true;
                NavigateHistory(-1);
            }
            else if (e.KeyCode == Keys.Down)
            {
                e.SuppressKeyPress = true;
                NavigateHistory(1);
            }
            else if (e.KeyCode == Keys.Escape && _running)
            {
                e.SuppressKeyPress = true;
                _runCts?.Cancel();
            }
        };

        _runBtn = Ui.Button("Chạy", ButtonStyle.Primary, 84);
        _runBtn.Location = new Point(700, 8);
        _runBtn.Click += async (_, _) =>
        {
            var command = _input.Text;
            _input.Text = "";
            await RunCommandAsync(command);
        };
        _stopBtn = Ui.Button("Dừng", ButtonStyle.Secondary, 76);
        _stopBtn.Location = new Point(616, 8);
        _stopBtn.Enabled = false;
        _stopBtn.Click += (_, _) =>
        {
            if (_running) _runCts?.Cancel();
        };
        _clearBtn = Ui.Button("Xóa", ButtonStyle.Secondary, 64);
        _clearBtn.Location = new Point(544, 8);
        _clearBtn.Click += (_, _) => _output.Clear();

        _inputBar.Controls.AddRange(new Control[] { prompt, _input, _clearBtn, _stopBtn, _runBtn });
        _inputBar.Resize += (_, _) =>
        {
            var width = _inputBar.ClientSize.Width;
            _runBtn.Location = new Point(Math.Max(0, width - _runBtn.Width), 8);
            _stopBtn.Location = new Point(Math.Max(0, _runBtn.Left - 8 - _stopBtn.Width), 8);
            _clearBtn.Location = new Point(Math.Max(0, _stopBtn.Left - 8 - _clearBtn.Width), 8);
            _input.Width = Math.Max(80, _clearBtn.Left - 8 - _input.Left);
        };

        root.Controls.Add(chips, 0, 0);
        root.Controls.Add(outputCard, 0, 1);
        root.Controls.Add(_inputBar, 0, 2);
        Controls.Add(root);

        AppendLine("Nhập lệnh shell bên dưới hoặc bấm một lệnh nhanh ở trên. Lệnh chạy trên thiết bị đang chọn.", Theme.Muted);
        AppendLine("", Theme.Text);
    }

    // ───────────────────────── Ghi output ─────────────────────────

    private void Append(string text, Color color)
    {
        if (_output.TextLength > 150000)
        {
            _output.Select(0, 40000);
            _output.SelectedText = "";
        }
        _output.SelectionStart = _output.TextLength;
        _output.SelectionLength = 0;
        _output.SelectionColor = color;
        _output.AppendText(text);
        _output.SelectionColor = _output.ForeColor;
        _output.ScrollToCaret();
    }

    private void AppendLine(string text, Color color) => Append(text + "\n", color);

    private void AppendOutput(string output, Color color) =>
        Append(output.Replace("\r\n", "\n").Replace('\r', '\n') + "\n", color);

    private static string NormalizeCommand(string? command) =>
        (command ?? "").Replace("\r", "").Replace("\n", "; ").Trim();

    // ───────────────────────── Lịch sử lệnh ─────────────────────────

    private void NavigateHistory(int delta)
    {
        if (_history.Count == 0) return;
        if (delta < 0)
        {
            if (_historyIndex > 0) _historyIndex--;
        }
        else
        {
            if (_historyIndex < _history.Count) _historyIndex++;
        }
        if (_historyIndex >= _history.Count)
        {
            _input.Text = "";
        }
        else
        {
            _input.Text = _history[_historyIndex];
        }
        _input.SelectionStart = _input.TextLength;
    }

    private void SetRunningUi(bool running)
    {
        _runBtn.Enabled = !running;
        _stopBtn.Enabled = running;
    }

    private async Task RunFromChipAsync(string command, string confirmTitle)
    {
        if (_running) return;
        var normalized = NormalizeCommand(command);
        if (normalized.Length == 0) return;
        _input.Text = normalized;
        await RunCommandAsync(normalized, showInInput: true);
    }

    private async Task RunCommandAsync(string command, bool showInInput = false)
    {
        command = NormalizeCommand(command);
        if (command.Length == 0) return;
        if (_running)
        {
            Host.SetStatus("Đang có lệnh chạy — bấm Dừng trước khi chạy lệnh mới.", StatusKind.Warning);
            return;
        }
        if (!RequireAdb())
        {
            AppendLine("Chưa tìm thấy adb.exe. Vào mục Kết nối để chọn đường dẫn adb.exe.", Theme.Danger);
            return;
        }
        if (!RequireOnlineDevice(out var serial))
        {
            var message = Host.CurrentDevice is null
                ? "Chưa có thiết bị nào được kết nối."
                : $"Thiết bị {Host.CurrentDevice.DisplayName} chưa sẵn sàng ({Host.CurrentDevice.StateLabel}).";
            AppendLine(message, Theme.Warning);
            return;
        }

        if (_history.Count == 0 || _history[^1] != command) _history.Add(command);
        if (_history.Count > 100) _history.RemoveAt(0);
        _historyIndex = _history.Count;
        if (!showInInput) _input.Text = "";

        _running = true;
        _runCts?.Dispose();
        _runCts = new CancellationTokenSource();
        SetRunningUi(true);
        AppendLine("$ adb shell " + command, Theme.Accent);
        Host.SetStatus("Đang chạy lệnh shell…");
        try
        {
            var result = await Host.Adb.ShellAsync(serial, command, 30000, _runCts.Token, log: false);
            var output = result.Combined;
            if (output.Length > 0) AppendOutput(output, Theme.Text);

            if (result.Canceled)
            {
                AppendLine("— Đã dừng lệnh —", Theme.Warning);
                Host.SetStatus("Đã dừng lệnh.", StatusKind.Warning);
            }
            else if (result.TimedOut)
            {
                AppendLine("— Hết thời gian chờ 30 giây (lệnh có thể vẫn đang chạy trên điện thoại) —", Theme.Warning);
                Host.SetStatus("Lệnh quá 30 giây đã bị dừng.", StatusKind.Warning);
            }
            else if (!result.Success && output.Length == 0)
            {
                AppendLine(result.FailMessage, Theme.Danger);
                Host.SetStatus($"Lệnh kết thúc với mã thoát {result.ExitCode}.", StatusKind.Warning);
            }
            else if (!result.Success)
            {
                AppendLine($"(mã thoát {result.ExitCode})", Theme.Muted);
                Host.SetStatus($"Lệnh kết thúc với mã thoát {result.ExitCode}.", StatusKind.Warning);
            }
            else
            {
                Host.SetStatus("Đã chạy lệnh xong.", StatusKind.Success);
            }
        }
        catch (Exception ex)
        {
            AppendLine("Lỗi: " + ex.Message, Theme.Danger);
            Host.SetStatus("Lỗi khi chạy lệnh.", StatusKind.Error);
        }
        finally
        {
            _running = false;
            SetRunningUi(false);
            AppendLine("", Theme.Text);
            if (showInInput) _input.Text = "";
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _runCts?.Cancel();
            _runCts?.Dispose();
        }
        base.Dispose(disposing);
    }
}
