namespace AdbTool.App.Pages;

/// <summary>Trang nhật ký: lưu các lệnh adb đã chạy cùng thời gian và kết quả.</summary>
internal sealed class LogPage : PageBase
{
    public override string Title => "Nhật ký";
    public override string Subtitle => "Các lệnh adb đã chạy cùng thời gian và kết quả";

    private readonly RichTextBox _box;
    private readonly Panel _toolbar;
    private readonly RoundedButton _copyBtn, _clearBtn;

    public LogPage(MainForm host) : base(host)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _toolbar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = new Padding(0) };
        var hint = Ui.Label("Lệnh adb và kết quả được ghi tự động. Tối đa 3.000 mục gần nhất.", Theme.Base, Theme.Muted);
        hint.Location = new Point(2, 14);
        _copyBtn = Ui.Button("Sao chép", ButtonStyle.Secondary, 96);
        _copyBtn.Click += (_, _) => CopyLog();
        _clearBtn = Ui.Button("Xóa nhật ký", ButtonStyle.Secondary, 112);
        _clearBtn.Click += (_, _) =>
        {
            Host.ClearLog();
            Host.SetStatus("Đã xóa nhật ký.", StatusKind.Info);
        };
        _toolbar.Controls.AddRange(new Control[] { hint, _copyBtn, _clearBtn });
        _toolbar.Resize += (_, _) =>
        {
            _copyBtn.Location = new Point(Math.Max(0, _toolbar.Width - _copyBtn.Width), 6);
            _clearBtn.Location = new Point(Math.Max(0, _copyBtn.Left - 8 - _clearBtn.Width), 6);
            hint.MaximumSize = new Size(Math.Max(100, _clearBtn.Left - 14), 0);
        };

        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Console,
            BorderColor = Theme.BorderSoft,
            CornerRadius = 12,
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 0, 10),
        };
        _box = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Console,
            ForeColor = Theme.Text,
            Font = Theme.MonoSmall,
            DetectUrls = false,
            WordWrap = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            HideSelection = false,
            TabStop = false,
        };
        card.Controls.Add(_box);

        root.Controls.Add(_toolbar, 0, 0);
        root.Controls.Add(card, 0, 1);
        Controls.Add(root);

        Host.LogAdded += OnLogAdded;
        Host.LogCleared += OnLogCleared;

        foreach (var line in Host.LogLines) AppendEntry(line, colorize: true);
    }

    private void AppendEntry(string entry, bool colorize)
    {
        if (_box.TextLength > 300000)
        {
            _box.Select(0, 80000);
            _box.SelectedText = "";
        }
        var lines = entry.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var isCommand = colorize && i == 0 && lines[i].Contains("$ adb", StringComparison.Ordinal);
            Append(lines[i] + "\n", isCommand ? Theme.Accent : Theme.Text);
        }
    }

    private void Append(string text, Color color)
    {
        _box.SelectionStart = _box.TextLength;
        _box.SelectionLength = 0;
        _box.SelectionColor = color;
        _box.AppendText(text);
        _box.SelectionColor = _box.ForeColor;
        _box.ScrollToCaret();
    }

    private void OnLogAdded(string entry)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(OnLogAdded), entry); } catch { /* form đang đóng */ }
            return;
        }
        AppendEntry(entry, colorize: true);
    }

    private void OnLogCleared()
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action(OnLogCleared)); } catch { /* form đang đóng */ }
            return;
        }
        _box.Clear();
    }

    private void CopyLog()
    {
        if (_box.TextLength == 0)
        {
            Host.SetStatus("Nhật ký đang trống.", StatusKind.Info);
            return;
        }
        try
        {
            Clipboard.SetText(_box.Text);
            Host.SetStatus("Đã sao chép nhật ký vào bộ nhớ tạm.", StatusKind.Success);
        }
        catch (Exception ex)
        {
            Host.SetStatus("Không sao chép được: " + ex.Message, StatusKind.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Host.LogAdded -= OnLogAdded;
            Host.LogCleared -= OnLogCleared;
        }
        base.Dispose(disposing);
    }
}
