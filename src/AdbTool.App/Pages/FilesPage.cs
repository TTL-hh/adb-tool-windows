using AdbTool.Core;

namespace AdbTool.App.Pages;

/// <summary>Trang chuyển tệp hai chiều giữa máy tính và điện thoại.</summary>
internal sealed class FilesPage : PageBase
{
    public override string Title => "Chuyển tệp";
    public override string Subtitle => "Đẩy tệp lên điện thoại và tải tệp về máy tính";

    private readonly ListBox _localFiles;
    private readonly TextBox _pushFolderBox, _pullRemoteBox, _pullLocalBox;
    private readonly RoundedButton _addFilesBtn, _removeFileBtn, _clearFilesBtn, _pushBtn, _pullBtn, _pullBrowseBtn;
    private readonly BusyBar _pushBusy, _pullBusy;
    private readonly Label _pushNote, _pullNote;
    private bool _pushing, _pulling;

    private static string DefaultLocalFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "AdbTool");

    public FilesPage(MainForm host) : base(host)
    {
        AutoScroll = true;
        var root = Ui.ScrollRoot();

        // ───────── Thẻ 1: push ─────────
        var card1 = Ui.Card(318);
        var title1 = Ui.Label("Gửi tệp lên điện thoại (push)", Theme.CardTitle, Theme.Text);
        title1.Location = new Point(20, 14);
        var hint1 = Ui.Note("Chọn tệp (có thể kéo thả vào danh sách) rồi đẩy vào thư mục có sẵn trên điện thoại.");
        hint1.Location = new Point(20, 44);
        hint1.Height = 20;

        _localFiles = new ListBox
        {
            Location = new Point(20, 72),
            Size = new Size(600, 88),
            BackColor = Theme.Input,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.Base,
            IntegralHeight = false,
            HorizontalScrollbar = true,
            SelectionMode = SelectionMode.One,
            AllowDrop = true,
        };
        _localFiles.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
        };
        _localFiles.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) AddLocalFiles(files);
        };
        _localFiles.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && !_pushing) RemoveSelectedLocalFile();
        };

        _addFilesBtn = Ui.Button("Chọn tệp...", ButtonStyle.Secondary, 108);
        _addFilesBtn.Location = new Point(20, 168);
        _addFilesBtn.Click += (_, _) => BrowseLocalFiles();
        _removeFileBtn = Ui.Button("Bỏ tệp đã chọn", ButtonStyle.Secondary, 132);
        _removeFileBtn.Location = new Point(136, 168);
        _removeFileBtn.Click += (_, _) => RemoveSelectedLocalFile();
        _clearFilesBtn = Ui.Button("Xóa hết", ButtonStyle.Secondary, 86);
        _clearFilesBtn.Location = new Point(276, 168);
        _clearFilesBtn.Click += (_, _) => _localFiles.Items.Clear();

        _pushFolderBox = Ui.Input(host.Settings.LastPushFolder, "/sdcard/Download");
        _pushFolderBox.Location = new Point(20, 215);
        _pushFolderBox.Width = 280;
        _pushBtn = Ui.Button("Đẩy lên thiết bị", ButtonStyle.Primary, 142);
        _pushBtn.Location = new Point(310, 214);
        _pushBtn.Click += async (_, _) => await PushAsync();
        _pushBusy = new BusyBar { Location = new Point(462, 230), Width = 96 };

        _pushNote = Ui.Note("");
        _pushNote.Location = new Point(20, 260);
        _pushNote.Height = 42;

        card1.Controls.AddRange(new Control[]
        {
            title1, hint1, _localFiles, _addFilesBtn, _removeFileBtn, _clearFilesBtn,
            _pushFolderBox, _pushBtn, _pushBusy, _pushNote,
        });
        card1.Resize += (_, _) =>
        {
            var width = Math.Max(120, card1.ClientSize.Width - 40);
            hint1.Width = width;
            _localFiles.Width = width;
            _pushNote.Width = width;
        };

        // ───────── Thẻ 2: pull ─────────
        var card2 = Ui.Card(260);
        var title2 = Ui.Label("Tải tệp từ điện thoại về máy tính (pull)", Theme.CardTitle, Theme.Text);
        title2.Location = new Point(20, 14);
        var hint2 = Ui.Note("Nhập đường dẫn tệp hoặc thư mục trên điện thoại, chọn thư mục lưu trên máy tính rồi bấm Tải về.");
        hint2.Location = new Point(20, 44);
        hint2.Height = 20;

        var remoteCap = Ui.Caption("Đường dẫn trên điện thoại");
        remoteCap.Location = new Point(20, 72);
        _pullRemoteBox = Ui.Input(host.Settings.LastPullRemote, "/sdcard/DCIM/Camera/IMG_001.jpg");
        _pullRemoteBox.Location = new Point(20, 92);
        _pullRemoteBox.Width = 380;

        var localCap = Ui.Caption("Thư mục lưu trên máy tính");
        localCap.Location = new Point(20, 132);
        _pullLocalBox = Ui.Input(string.IsNullOrWhiteSpace(host.Settings.LastPullLocal) ? DefaultLocalFolder : host.Settings.LastPullLocal, DefaultLocalFolder);
        _pullLocalBox.Location = new Point(20, 151);
        _pullLocalBox.Width = 400;
        _pullBrowseBtn = Ui.Button("Chọn thư mục...", ButtonStyle.Secondary, 120);
        _pullBrowseBtn.Location = new Point(430, 150);
        _pullBrowseBtn.Click += (_, _) => BrowsePullFolder();

        _pullBtn = Ui.Button("Tải về máy", ButtonStyle.Primary, 130);
        _pullBtn.Location = new Point(20, 198);
        _pullBtn.Click += async (_, _) => await PullAsync();
        _pullBusy = new BusyBar { Location = new Point(162, 214), Width = 96 };
        _pullNote = Ui.Note("");
        _pullNote.Location = new Point(274, 193);
        _pullNote.Height = 48;

        card2.Controls.AddRange(new Control[]
        {
            title2, hint2, remoteCap, _pullRemoteBox, localCap, _pullLocalBox, _pullBrowseBtn,
            _pullBtn, _pullBusy, _pullNote,
        });
        card2.Resize += (_, _) =>
        {
            var width = card2.ClientSize.Width;
            hint2.Width = Math.Max(120, width - 40);
            _pullBrowseBtn.Location = new Point(Math.Max(20, width - 20 - _pullBrowseBtn.Width), 150);
            _pullLocalBox.Width = Math.Max(60, _pullBrowseBtn.Left - 8 - 20);
            _pullNote.Width = Math.Max(100, width - 274 - 20);
        };

        Ui.AddRow(root, card1);
        Ui.AddRow(root, card2);
        Controls.Add(root);
    }

    // ───────────────────────── Push ─────────────────────────

    private void ShowPushNote(string message, Color color)
    {
        _pushNote.Text = message;
        _pushNote.ForeColor = color;
    }

    private void BrowseLocalFiles()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp để gửi lên điện thoại",
            Filter = "Tất cả tệp (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) AddLocalFiles(dialog.FileNames);
    }

    private void AddLocalFiles(IEnumerable<string> files)
    {
        var added = 0;
        foreach (var file in files)
        {
            if (string.IsNullOrWhiteSpace(file)) continue;
            string full;
            try { full = Path.GetFullPath(file); } catch { continue; }
            if (!File.Exists(full)) continue;
            if (_localFiles.Items.Cast<string>().Any(existing => string.Equals(existing, full, StringComparison.OrdinalIgnoreCase))) continue;
            _localFiles.Items.Add(full);
            added++;
        }
        if (added > 0) ShowPushNote($"Đã thêm {added} tệp vào danh sách.", Theme.Muted);
        else ShowPushNote("Không có tệp mới nào được thêm (chỉ nhận tệp tồn tại, không trùng lặp).", Theme.Warning);
    }

    private void RemoveSelectedLocalFile()
    {
        var index = _localFiles.SelectedIndex;
        if (index >= 0) _localFiles.Items.RemoveAt(index);
    }

    private void SetPushBusy(bool busy)
    {
        _addFilesBtn.Enabled = !busy;
        _removeFileBtn.Enabled = !busy;
        _clearFilesBtn.Enabled = !busy;
        _pushBtn.Enabled = !busy;
        _pushFolderBox.Enabled = !busy;
        _localFiles.Enabled = !busy;
        _pushBusy.Running = busy;
    }

    private static bool LooksLikeDeviceLost(AdbResult result)
    {
        var text = result.Combined;
        return text.Contains("device offline", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("no devices/emulators found", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("device unauthorized", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("device '", StringComparison.OrdinalIgnoreCase) && text.Contains("not found", StringComparison.OrdinalIgnoreCase);
    }

    private async Task PushAsync()
    {
        if (_pushing) return;
        var files = _localFiles.Items.Cast<string>().ToList();
        if (files.Count == 0)
        {
            ShowPushNote("Chưa chọn tệp nào. Bấm “Chọn tệp...” hoặc kéo thả tệp vào danh sách.", Theme.Warning);
            Host.SetStatus("Chưa chọn tệp nào để gửi lên điện thoại.", StatusKind.Warning);
            return;
        }
        if (!RequireAdb()) return;
        if (!RequireOnlineDevice(out var serial))
        {
            ShowPushNote("Chưa có thiết bị trực tuyến. Kiểm tra kết nối rồi thử lại.", Theme.Danger);
            return;
        }

        var remote = _pushFolderBox.Text.Trim();
        if (remote.Length == 0 || !remote.StartsWith('/'))
        {
            ShowPushNote("Thư mục đích phải là đường dẫn tuyệt đối trên điện thoại, ví dụ /sdcard/Download.", Theme.Danger);
            _pushFolderBox.Focus();
            return;
        }
        Host.Settings.LastPushFolder = remote;
        Host.SaveSettings();

        _pushing = true;
        SetPushBusy(true);
        var total = files.Count;
        var ok = 0;
        var fail = 0;
        var lastError = "";
        try
        {
            for (var i = 0; i < total; i++)
            {
                var file = files[i];
                var name = Path.GetFileName(file);
                if (!File.Exists(file))
                {
                    fail++;
                    lastError = $"Không tìm thấy tệp: {name}";
                    continue;
                }

                ShowPushNote($"Đang đẩy ({i + 1}/{total}): {name}…", Theme.Muted);
                Host.SetStatus($"Đang đẩy {name}…");
                var result = await Host.Adb.PushAsync(serial, file, remote);
                if (result.Success)
                {
                    ok++;
                    _localFiles.Items.Remove(file);
                }
                else
                {
                    fail++;
                    lastError = result.TimedOut
                        ? "Hết thời gian chờ khi đẩy tệp."
                        : $"Không đẩy được {name}: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 140);
                    if (LooksLikeDeviceLost(result)) break;
                }
            }
        }
        catch (Exception ex)
        {
            fail++;
            lastError = "Lỗi không mong đợi: " + ex.Message;
        }
        finally
        {
            _pushing = false;
            SetPushBusy(false);
        }

        if (fail == 0 && ok > 0)
        {
            var message = $"Đã đẩy {ok}/{total} tệp lên {remote}.";
            ShowPushNote(message, Theme.Success);
            Host.SetStatus(message, StatusKind.Success);
        }
        else if (ok > 0)
        {
            var message = $"Đã đẩy {ok}/{total} tệp lên {remote}. Lỗi: {lastError}";
            ShowPushNote(message, Theme.Warning);
            Host.SetStatus($"Đã đẩy {ok}/{total} tệp lên điện thoại.", StatusKind.Warning);
        }
        else
        {
            var message = lastError.Length > 0 ? lastError : "Đẩy tệp thất bại.";
            ShowPushNote(message, Theme.Danger);
            Host.SetStatus(AdbParsers.Truncate(message.Replace('\n', ' '), 140), StatusKind.Error);
        }
    }

    // ───────────────────────── Pull ─────────────────────────

    private void ShowPullNote(string message, Color color)
    {
        _pullNote.Text = message;
        _pullNote.ForeColor = color;
    }

    private void BrowsePullFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Chọn thư mục lưu tệp tải về trên máy tính",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
        };
        var current = _pullLocalBox.Text.Trim();
        if (Directory.Exists(current)) dialog.SelectedPath = current;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _pullLocalBox.Text = dialog.SelectedPath;
        Host.Settings.LastPullLocal = dialog.SelectedPath;
        Host.SaveSettings();
    }

    private void SetPullBusy(bool busy)
    {
        _pullBtn.Enabled = !busy;
        _pullBrowseBtn.Enabled = !busy;
        _pullRemoteBox.Enabled = !busy;
        _pullLocalBox.Enabled = !busy;
        _pullBusy.Running = busy;
    }

    private async Task PullAsync()
    {
        if (_pulling) return;
        if (!RequireAdb()) return;
        if (!RequireOnlineDevice(out var serial))
        {
            ShowPullNote("Chưa có thiết bị trực tuyến. Kiểm tra kết nối rồi thử lại.", Theme.Danger);
            return;
        }

        var remote = _pullRemoteBox.Text.Trim();
        if (remote.Length == 0 || !remote.StartsWith('/'))
        {
            ShowPullNote("Đường dẫn trên điện thoại phải bắt đầu bằng “/”, ví dụ /sdcard/Download/anh.jpg hoặc /sdcard/DCIM/Camera/.", Theme.Danger);
            _pullRemoteBox.Focus();
            return;
        }
        var localFolder = _pullLocalBox.Text.Trim();
        if (localFolder.Length == 0)
        {
            ShowPullNote("Chưa chọn thư mục lưu trên máy tính.", Theme.Danger);
            return;
        }
        try
        {
            Directory.CreateDirectory(localFolder);
        }
        catch (Exception ex)
        {
            ShowPullNote("Không tạo được thư mục lưu: " + ex.Message, Theme.Danger);
            return;
        }

        Host.Settings.LastPullRemote = remote;
        Host.Settings.LastPullLocal = localFolder;
        Host.SaveSettings();

        _pulling = true;
        SetPullBusy(true);
        ShowPullNote($"Đang tải {remote}…", Theme.Muted);
        Host.SetStatus("Đang tải tệp từ điện thoại về máy tính…");
        try
        {
            var result = await Host.Adb.PullAsync(serial, remote, localFolder);
            if (result.Success)
            {
                var message = $"Đã tải xong vào {localFolder}";
                ShowPullNote(message, Theme.Success);
                Host.SetStatus(message + ".", StatusKind.Success);
            }
            else
            {
                var message = result.TimedOut
                    ? "Hết thời gian chờ khi tải tệp."
                    : "Tải về thất bại: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 150);
                ShowPullNote(message, Theme.Danger);
                Host.SetStatus(AdbParsers.Truncate(message.Replace('\n', ' '), 140), StatusKind.Error);
            }
        }
        catch (Exception ex)
        {
            ShowPullNote("Lỗi không mong đợi: " + ex.Message, Theme.Danger);
            Host.SetStatus("Lỗi khi tải tệp về máy.", StatusKind.Error);
        }
        finally
        {
            _pulling = false;
            SetPullBusy(false);
        }
    }
}
