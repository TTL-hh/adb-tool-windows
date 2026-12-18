using System.Diagnostics;
using AdbTool.Core;

namespace AdbTool.App.Pages;

/// <summary>Trang chụp màn hình điện thoại và xem trước ảnh.</summary>
internal sealed class ScreenshotPage : PageBase
{
    public override string Title => "Chụp màn hình";
    public override string Subtitle => "Chụp màn hình điện thoại, lưu PNG và xem trước ngay";

    private readonly TextBox _folderBox;
    private readonly RoundedButton _captureBtn, _browseBtn, _openFolderBtn;
    private readonly CheckBox _chkOpen;
    private readonly BusyBar _busyBar;
    private readonly Label _note, _previewHint;
    private readonly PictureBox _preview;
    private Image? _currentImage;
    private bool _capturing;

    public ScreenshotPage(MainForm host) : base(host)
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 180f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // ───────── Thẻ trên: tuỳ chọn & nút chụp ─────────
        var topCard = Ui.Card(166);
        topCard.Margin = new Padding(0, 0, 0, 14);

        var title = Ui.Label("Chụp màn hình", Theme.CardTitle, Theme.Text);
        title.Location = new Point(20, 14);
        var folderCap = Ui.Caption("Thư mục lưu ảnh");
        folderCap.Location = new Point(20, 44);

        _folderBox = Ui.Input(host.Settings.ScreenshotFolder, AppSettings.DefaultScreenshotFolder);
        _folderBox.Location = new Point(20, 63);
        _folderBox.Width = 400;

        _openFolderBtn = Ui.Button("Mở thư mục", ButtonStyle.Secondary, 104);
        _openFolderBtn.Location = new Point(540, 62);
        _openFolderBtn.Click += (_, _) => OpenFolder();

        _browseBtn = Ui.Button("Chọn thư mục...", ButtonStyle.Secondary, 120);
        _browseBtn.Location = new Point(412, 62);
        _browseBtn.Click += (_, _) => BrowseFolder();

        _captureBtn = Ui.Button("Chụp màn hình", ButtonStyle.Primary, 150);
        _captureBtn.Location = new Point(20, 110);
        _captureBtn.Click += async (_, _) => await CaptureAsync();

        _chkOpen = Ui.Check("Mở ảnh sau khi chụp", host.Settings.OpenScreenshotAfterCapture);
        _chkOpen.Location = new Point(186, 117);

        _busyBar = new BusyBar { Location = new Point(392, 127), Width = 80 };

        _note = Ui.Note("");
        _note.Location = new Point(486, 106);
        _note.Height = 44;

        topCard.Controls.AddRange(new Control[]
        {
            title, folderCap, _folderBox, _browseBtn, _openFolderBtn, _captureBtn, _chkOpen, _busyBar, _note,
        });
        topCard.Resize += (_, _) =>
        {
            var width = topCard.ClientSize.Width;
            _openFolderBtn.Location = new Point(Math.Max(20, width - 20 - _openFolderBtn.Width), 62);
            _browseBtn.Location = new Point(Math.Max(20, _openFolderBtn.Left - 8 - _browseBtn.Width), 62);
            _folderBox.Width = Math.Max(60, _browseBtn.Left - 8 - 20);
            _note.Width = Math.Max(60, width - 486 - 20);
        };

        // ───────── Thẻ dưới: xem trước ảnh ─────────
        var previewCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            BorderColor = Theme.BorderSoft,
            CornerRadius = 12,
            Padding = new Padding(10),
            Margin = new Padding(0),
        };
        _preview = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Console,
            SizeMode = PictureBoxSizeMode.Zoom,
        };
        _previewHint = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Chưa có ảnh. Bấm “Chụp màn hình” để chụp màn hình điện thoại.",
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.Muted,
            BackColor = Theme.Console,
            Font = Theme.Base,
            UseMnemonic = false,
        };
        previewCard.Controls.Add(_preview);
        previewCard.Controls.Add(_previewHint);
        _previewHint.BringToFront();

        root.Controls.Add(topCard, 0, 0);
        root.Controls.Add(previewCard, 0, 1);
        Controls.Add(root);
    }

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Chọn thư mục lưu ảnh chụp màn hình",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
        };
        var current = _folderBox.Text.Trim();
        if (Directory.Exists(current)) dialog.SelectedPath = current;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _folderBox.Text = dialog.SelectedPath;
        Host.Settings.ScreenshotFolder = dialog.SelectedPath;
        Host.SaveSettings();
    }

    private void OpenFolder()
    {
        var folder = _folderBox.Text.Trim();
        if (folder.Length == 0)
        {
            ShowNote("Chưa chọn thư mục lưu ảnh.", Theme.Danger);
            return;
        }
        try
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowNote("Không mở được thư mục: " + ex.Message, Theme.Danger);
            Host.SetStatus("Không mở được thư mục ảnh.", StatusKind.Error);
        }
    }

    private void ShowNote(string message, Color color)
    {
        _note.Text = message;
        _note.ForeColor = color;
    }

    private static string BuildScreenshotPath(string folder)
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var path = Path.Combine(folder, $"screenshot_{stamp}.png");
        var counter = 2;
        while (File.Exists(path))
        {
            path = Path.Combine(folder, $"screenshot_{stamp}_{counter}.png");
            counter++;
        }
        return path;
    }

    private void ShowPreview(string path)
    {
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var temp = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            var image = new Bitmap(temp);
            var old = _currentImage;
            _currentImage = image;
            _preview.Image = image;
            _previewHint.Visible = false;
            old?.Dispose();
        }
        catch
        {
            _preview.Image = null;
            _previewHint.Visible = true;
        }
    }

    private static void OpenWithShell(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch
        {
            // Không có ứng dụng xem ảnh mặc định — bỏ qua, ảnh vẫn đã được lưu
        }
    }

    private async Task CaptureAsync()
    {
        if (_capturing) return;
        if (!RequireAdb() || !RequireOnlineDevice(out var serial))
        {
            ShowNote("Chưa có thiết bị trực tuyến. Kiểm tra kết nối rồi thử lại.", Theme.Danger);
            return;
        }

        var folder = _folderBox.Text.Trim();
        if (folder.Length == 0)
        {
            ShowNote("Chưa chọn thư mục lưu ảnh.", Theme.Danger);
            return;
        }
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex)
        {
            ShowNote("Không tạo được thư mục: " + ex.Message, Theme.Danger);
            Host.SetStatus("Thư mục lưu ảnh không hợp lệ.", StatusKind.Error);
            return;
        }

        Host.Settings.ScreenshotFolder = folder;
        Host.Settings.OpenScreenshotAfterCapture = _chkOpen.Checked;
        Host.SaveSettings();

        _capturing = true;
        _captureBtn.Enabled = false;
        _busyBar.Running = true;
        ShowNote("Đang chụp màn hình…", Theme.Muted);
        Host.SetStatus("Đang chụp màn hình…");
        try
        {
            var shot = await Host.Adb.CaptureScreenshotAsync(serial);
            if (!shot.Success)
            {
                var message = shot.FailMessage;
                ShowNote(message, Theme.Danger);
                Host.SetStatus("Chụp màn hình thất bại: " + AdbParsers.Truncate(message.Replace('\n', ' '), 110), StatusKind.Error);
                return;
            }

            var path = BuildScreenshotPath(folder);
            await File.WriteAllBytesAsync(path, shot.Data);
            ShowPreview(path);
            ShowNote("Đã lưu: " + path, Theme.Success);
            Host.SetStatus("Đã lưu ảnh chụp: " + path, StatusKind.Success);
            if (_chkOpen.Checked) OpenWithShell(path);
        }
        catch (Exception ex)
        {
            ShowNote("Lỗi khi lưu ảnh: " + ex.Message, Theme.Danger);
            Host.SetStatus("Không lưu được ảnh chụp: " + AdbParsers.Truncate(ex.Message, 100), StatusKind.Error);
        }
        finally
        {
            _capturing = false;
            _captureBtn.Enabled = true;
            _busyBar.Running = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _preview.Image = null;
            _currentImage?.Dispose();
            _currentImage = null;
        }
        base.Dispose(disposing);
    }
}
