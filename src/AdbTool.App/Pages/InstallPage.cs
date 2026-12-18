using AdbTool.Core;

namespace AdbTool.App.Pages;

/// <summary>Trang cài đặt APK, gỡ ứng dụng và xem danh sách ứng dụng bên thứ ba.</summary>
internal sealed class InstallPage : PageBase
{
    public override string Title => "Cài ứng dụng";
    public override string Subtitle => "Cài APK, gỡ ứng dụng và xem ứng dụng bên thứ ba";

    private readonly ListBox _apkList, _packageList;
    private readonly TextBox _pkgInput;
    private readonly CheckBox _chkReplace, _chkDowngrade;
    private readonly RoundedButton _addApksBtn, _removeApkBtn, _clearApksBtn, _installBtn, _cancelInstallBtn, _uninstallBtn, _loadPackagesBtn;
    private readonly BusyBar _installBusy;
    private readonly Label _installNote, _uninstallNote;
    private CancellationTokenSource? _installCts;
    private bool _installing, _loadingPackages, _refreshingPackages;

    public InstallPage(MainForm host) : base(host)
    {
        AutoScroll = true;
        var root = Ui.ScrollRoot();

        // ───────── Thẻ 1: cài APK ─────────
        var card1 = Ui.Card(318);
        var title1 = Ui.Label("Cài đặt APK", Theme.CardTitle, Theme.Text);
        title1.Location = new Point(20, 14);
        var hint1 = Ui.Note("Chọn một hoặc nhiều tệp .apk (có thể kéo thả vào danh sách) để cài lên thiết bị đang chọn.");
        hint1.Location = new Point(20, 44);
        hint1.Height = 20;

        _apkList = new ListBox
        {
            Location = new Point(20, 72),
            Size = new Size(600, 104),
            BackColor = Theme.Input,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.Base,
            IntegralHeight = false,
            HorizontalScrollbar = true,
            SelectionMode = SelectionMode.One,
            AllowDrop = true,
        };
        _apkList.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
        };
        _apkList.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) AddApkFiles(files);
        };
        _apkList.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) RemoveSelectedApk();
        };

        _addApksBtn = Ui.Button("Chọn APK...", ButtonStyle.Secondary, 112);
        _addApksBtn.Location = new Point(20, 186);
        _addApksBtn.Click += (_, _) => BrowseApks();
        _removeApkBtn = Ui.Button("Bỏ tệp đã chọn", ButtonStyle.Secondary, 132);
        _removeApkBtn.Location = new Point(140, 186);
        _removeApkBtn.Click += (_, _) => RemoveSelectedApk();
        _clearApksBtn = Ui.Button("Xóa hết", ButtonStyle.Secondary, 86);
        _clearApksBtn.Location = new Point(280, 186);
        _clearApksBtn.Click += (_, _) => _apkList.Items.Clear();

        _chkReplace = Ui.Check("Ghi đè bản cũ (-r)", true);
        _chkReplace.Location = new Point(22, 234);
        _chkDowngrade = Ui.Check("Cho phép hạ cấp (-d)", false);
        _chkDowngrade.Location = new Point(210, 234);

        _installBtn = Ui.Button("Cài đặt", ButtonStyle.Primary, 112);
        _installBtn.Location = new Point(20, 272);
        _installBtn.Click += async (_, _) => await InstallAsync();
        _cancelInstallBtn = Ui.Button("Dừng", ButtonStyle.Secondary, 78);
        _cancelInstallBtn.Location = new Point(140, 272);
        _cancelInstallBtn.Enabled = false;
        _cancelInstallBtn.Click += (_, _) =>
        {
            if (_installing) _installCts?.Cancel();
        };
        _installBusy = new BusyBar { Location = new Point(232, 287), Width = 110 };
        _installNote = Ui.Note("");
        _installNote.Location = new Point(356, 270);
        _installNote.Height = 46;

        card1.Controls.AddRange(new Control[]
        {
            title1, hint1, _apkList, _addApksBtn, _removeApkBtn, _clearApksBtn,
            _chkReplace, _chkDowngrade, _installBtn, _cancelInstallBtn, _installBusy, _installNote,
        });
        card1.Resize += (_, _) =>
        {
            var width = Math.Max(120, card1.ClientSize.Width - 40);
            hint1.Width = width;
            _apkList.Width = width;
            _installNote.Width = Math.Max(60, card1.ClientSize.Width - 356 - 20);
        };

        // ───────── Thẻ 2: gỡ ứng dụng & danh sách ─────────
        var card2 = Ui.Card(272);
        var title2 = Ui.Label("Gỡ ứng dụng & danh sách ứng dụng", Theme.CardTitle, Theme.Text);
        title2.Location = new Point(20, 14);
        var hint2 = Ui.Note("Chọn ứng dụng trong danh sách hoặc gõ tên gói (ví dụ com.example.app) rồi bấm Gỡ ứng dụng.");
        hint2.Location = new Point(20, 44);
        hint2.Height = 20;

        _pkgInput = Ui.Input("", "com.example.app");
        _pkgInput.Location = new Point(20, 71);
        _pkgInput.Width = 300;
        _uninstallBtn = Ui.Button("Gỡ ứng dụng", ButtonStyle.Danger, 126);
        _uninstallBtn.Location = new Point(330, 70);
        _uninstallBtn.Click += async (_, _) => await UninstallAsync();
        _loadPackagesBtn = Ui.Button("Tải danh sách ứng dụng", ButtonStyle.Secondary, 178);
        _loadPackagesBtn.Location = new Point(464, 70);
        _loadPackagesBtn.Click += async (_, _) => await LoadPackagesAsync();

        _uninstallNote = Ui.Note("");
        _uninstallNote.Location = new Point(20, 112);
        _uninstallNote.Height = 22;

        _packageList = new ListBox
        {
            Location = new Point(20, 140),
            Size = new Size(600, 110),
            BackColor = Theme.Input,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.Base,
            IntegralHeight = false,
            HorizontalScrollbar = true,
            SelectionMode = SelectionMode.One,
        };
        _packageList.SelectedIndexChanged += (_, _) =>
        {
            if (_refreshingPackages) return;
            if (_packageList.SelectedItem is string package) _pkgInput.Text = package;
        };

        card2.Controls.AddRange(new Control[] { title2, hint2, _pkgInput, _uninstallBtn, _loadPackagesBtn, _uninstallNote, _packageList });
        card2.Resize += (_, _) =>
        {
            var width = Math.Max(120, card2.ClientSize.Width - 40);
            hint2.Width = width;
            _uninstallNote.Width = width;
            _packageList.Width = width;
        };

        Ui.AddRow(root, card1);
        Ui.AddRow(root, card2);
        Controls.Add(root);
    }

    public override void OnCurrentDeviceChanged()
    {
        _refreshingPackages = true;
        try { _packageList.Items.Clear(); }
        finally { _refreshingPackages = false; }
    }

    // ───────────────────────── Chọn APK ─────────────────────────

    private void BrowseApks()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp APK",
            Filter = "Ứng dụng Android (*.apk)|*.apk|Tất cả tệp (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true,
        };
        if (Directory.Exists(Host.Settings.LastInstallFolder))
        {
            try { dialog.InitialDirectory = Host.Settings.LastInstallFolder; } catch { /* bỏ qua */ }
        }
        if (dialog.ShowDialog(this) == DialogResult.OK) AddApkFiles(dialog.FileNames);
    }

    private void AddApkFiles(IEnumerable<string> files)
    {
        var added = 0;
        string? firstDir = null;
        foreach (var file in files)
        {
            if (string.IsNullOrWhiteSpace(file)) continue;
            if (!file.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) continue;
            string full;
            try { full = Path.GetFullPath(file); } catch { continue; }
            if (!File.Exists(full)) continue;
            if (_apkList.Items.Cast<string>().Any(existing => string.Equals(existing, full, StringComparison.OrdinalIgnoreCase))) continue;
            _apkList.Items.Add(full);
            added++;
            firstDir ??= Path.GetDirectoryName(full);
        }

        if (added > 0 && !string.IsNullOrEmpty(firstDir))
        {
            Host.Settings.LastInstallFolder = firstDir;
            Host.SaveSettings();
            ShowInstallNote($"Đã thêm {added} tệp APK vào danh sách.", Theme.Muted);
        }
        else if (added == 0)
        {
            ShowInstallNote("Không có tệp .apk mới nào được thêm (chỉ nhận tệp .apk còn tồn tại, không trùng lặp).", Theme.Warning);
        }
    }

    private void RemoveSelectedApk()
    {
        if (_installing) return;
        var index = _apkList.SelectedIndex;
        if (index >= 0) _apkList.Items.RemoveAt(index);
    }

    // ───────────────────────── Cài đặt ─────────────────────────

    private void ShowInstallNote(string message, Color color)
    {
        _installNote.Text = message;
        _installNote.ForeColor = color;
    }

    private void SetInstallBusy(bool busy)
    {
        _installBtn.Enabled = !busy;
        _cancelInstallBtn.Enabled = busy;
        _addApksBtn.Enabled = !busy;
        _removeApkBtn.Enabled = !busy;
        _clearApksBtn.Enabled = !busy;
        _chkReplace.Enabled = !busy;
        _chkDowngrade.Enabled = !busy;
        _apkList.Enabled = !busy;
        _installBusy.Running = busy;
    }

    private async Task InstallAsync()
    {
        if (_installing) return;
        var files = _apkList.Items.Cast<string>().ToList();
        if (files.Count == 0)
        {
            ShowInstallNote("Chưa chọn tệp APK nào. Bấm “Chọn APK...” hoặc kéo thả tệp .apk vào danh sách.", Theme.Warning);
            Host.SetStatus("Chưa chọn tệp APK nào để cài.", StatusKind.Warning);
            return;
        }
        if (!RequireAdb()) return;
        if (!RequireOnlineDevice(out var serial))
        {
            ShowInstallNote("Chưa có thiết bị trực tuyến. Kiểm tra kết nối rồi thử lại.", Theme.Danger);
            return;
        }

        _installing = true;
        _installCts?.Dispose();
        _installCts = new CancellationTokenSource();
        var ct = _installCts.Token;
        SetInstallBusy(true);

        var ok = 0;
        var fail = 0;
        var canceled = false;
        var lastError = "";
        try
        {
            for (var i = 0; i < files.Count; i++)
            {
                if (ct.IsCancellationRequested)
                {
                    canceled = true;
                    break;
                }
                var file = files[i];
                var name = Path.GetFileName(file);
                if (!File.Exists(file))
                {
                    fail++;
                    lastError = $"Không tìm thấy tệp: {name}";
                    continue;
                }

                ShowInstallNote($"Đang cài ({i + 1}/{files.Count}): {name}…", Theme.Muted);
                Host.SetStatus($"Đang cài {name}…");
                var result = await Host.Adb.InstallAsync(serial, file, _chkReplace.Checked, _chkDowngrade.Checked, ct);
                if (result.Canceled)
                {
                    canceled = true;
                    break;
                }
                var outcome = result.TimedOut
                    ? new OperationOutcome(false, "Hết thời gian chờ khi cài đặt.")
                    : AdbParsers.InterpretInstall(result.Combined, result.ExitCode);
                if (outcome.Success)
                {
                    ok++;
                    _apkList.Items.Remove(file);
                }
                else
                {
                    fail++;
                    lastError = outcome.Message;
                }

                // Thiết bị mất kết nối giữa chừng thì dừng sớm thay vì lỗi hàng loạt
                if (outcome.Message.Contains("chưa cấp quyền gỡ lỗi", StringComparison.OrdinalIgnoreCase) ||
                    outcome.Message.Contains("ngoại tuyến", StringComparison.OrdinalIgnoreCase) ||
                    outcome.Message.Contains("Không tìm thấy thiết bị", StringComparison.OrdinalIgnoreCase))
                    break;
            }
        }
        catch (Exception ex)
        {
            fail++;
            lastError = "Lỗi không mong đợi: " + ex.Message;
        }
        finally
        {
            _installing = false;
            SetInstallBusy(false);
        }

        string message;
        Color color;
        if (canceled)
        {
            message = ok > 0 ? $"Đã dừng. Cài thành công {ok} tệp trước khi dừng." : "Đã dừng cài đặt.";
            color = Theme.Warning;
            Host.SetStatus(message, StatusKind.Warning);
        }
        else if (fail == 0 && ok > 0)
        {
            message = $"Cài đặt thành công {ok} tệp APK.";
            color = Theme.Success;
            Host.SetStatus(message, StatusKind.Success);
        }
        else if (ok > 0)
        {
            message = $"Cài thành công {ok} tệp, lỗi {fail} tệp. Lỗi gần nhất: {lastError}";
            color = Theme.Warning;
            Host.SetStatus($"Cài xong {ok}/{ok + fail} tệp.", StatusKind.Warning);
        }
        else
        {
            message = lastError.Length > 0 ? lastError : "Cài đặt thất bại.";
            color = Theme.Danger;
            Host.SetStatus(AdbParsers.Truncate(message.Replace('\n', ' '), 140), StatusKind.Error);
        }
        ShowInstallNote(message, color);
    }

    // ───────────────────────── Gỡ ứng dụng & danh sách ─────────────────────────

    private void ShowUninstallNote(string message, Color color)
    {
        _uninstallNote.Text = message;
        _uninstallNote.ForeColor = color;
    }

    private async Task LoadPackagesAsync()
    {
        if (_loadingPackages) return;
        if (!RequireAdb() || !RequireOnlineDevice(out var serial)) return;

        _loadingPackages = true;
        _loadPackagesBtn.Enabled = false;
        var oldText = _loadPackagesBtn.Text;
        _loadPackagesBtn.Text = "Đang tải…";
        ShowUninstallNote("Đang tải danh sách ứng dụng bên thứ ba…", Theme.Muted);
        Host.SetStatus("Đang tải danh sách ứng dụng…");
        try
        {
            var result = await Host.Adb.ShellAsync(serial, "pm list packages -3", 20000, log: false);
            if (!result.Success)
            {
                ShowUninstallNote("Không tải được danh sách: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 120), Theme.Danger);
                Host.SetStatus("Không tải được danh sách ứng dụng.", StatusKind.Error);
                return;
            }
            var packages = AdbParsers.ParsePackages(result.StdOut);
            _refreshingPackages = true;
            try
            {
                _packageList.BeginUpdate();
                _packageList.Items.Clear();
                foreach (var package in packages) _packageList.Items.Add(package);
            }
            finally
            {
                _packageList.EndUpdate();
                _refreshingPackages = false;
            }

            if (packages.Count == 0)
            {
                ShowUninstallNote("Thiết bị không có ứng dụng bên thứ ba nào.", Theme.Muted);
                Host.SetStatus("Không có ứng dụng bên thứ ba trên thiết bị.", StatusKind.Info);
            }
            else
            {
                var message = $"Đã tải {packages.Count} ứng dụng bên thứ ba. Chọn một dòng để điền tên gói.";
                ShowUninstallNote(message, Theme.Success);
                Host.SetStatus(message, StatusKind.Success);
            }
        }
        catch (Exception ex)
        {
            ShowUninstallNote("Lỗi khi tải danh sách: " + ex.Message, Theme.Danger);
        }
        finally
        {
            _loadingPackages = false;
            _loadPackagesBtn.Enabled = true;
            _loadPackagesBtn.Text = oldText;
        }
    }

    private async Task UninstallAsync()
    {
        if (!RequireAdb() || !RequireOnlineDevice(out var serial)) return;
        var package = _pkgInput.Text.Trim();
        if (!AdbParsers.IsValidPackageName(package))
        {
            ShowUninstallNote("Tên gói không hợp lệ. Ví dụ đúng: com.example.app", Theme.Danger);
            _pkgInput.Focus();
            return;
        }

        var deviceName = Host.CurrentDevice?.DisplayName ?? serial;
        var answer = MessageBox.Show(
            this,
            $"Gỡ cài đặt “{package}” khỏi {deviceName}?\nDữ liệu của ứng dụng trên điện thoại sẽ bị xóa.",
            "Gỡ ứng dụng",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        _uninstallBtn.Enabled = false;
        _pkgInput.Enabled = false;
        ShowUninstallNote($"Đang gỡ {package}…", Theme.Muted);
        Host.SetStatus($"Đang gỡ {package}…");
        try
        {
            var result = await Host.Adb.UninstallAsync(serial, package);
            var text = result.Combined;
            if (result.Success && text.Contains("Success", StringComparison.OrdinalIgnoreCase))
            {
                var message = $"Đã gỡ cài đặt {package}.";
                ShowUninstallNote(message, Theme.Success);
                Host.SetStatus(message, StatusKind.Success);
                RemovePackageFromList(package);
            }
            else if (text.Contains("not installed", StringComparison.OrdinalIgnoreCase) || text.Contains("DELETE_FAILED", StringComparison.OrdinalIgnoreCase))
            {
                var message = text.Contains("not installed", StringComparison.OrdinalIgnoreCase)
                    ? $"Ứng dụng {package} không có trên thiết bị."
                    : "Không gỡ được: " + AdbParsers.Truncate(text.Replace('\n', ' '), 160);
                ShowUninstallNote(message, Theme.Danger);
                Host.SetStatus(AdbParsers.Truncate(message, 140), StatusKind.Error);
            }
            else
            {
                var message = "Không gỡ được: " + AdbParsers.Truncate(result.FailMessage.Replace('\n', ' '), 160);
                ShowUninstallNote(message, Theme.Danger);
                Host.SetStatus(AdbParsers.Truncate(message, 140), StatusKind.Error);
            }
        }
        catch (Exception ex)
        {
            ShowUninstallNote("Lỗi khi gỡ ứng dụng: " + ex.Message, Theme.Danger);
        }
        finally
        {
            _uninstallBtn.Enabled = true;
            _pkgInput.Enabled = true;
        }
    }

    private void RemovePackageFromList(string package)
    {
        _refreshingPackages = true;
        try
        {
            for (var i = _packageList.Items.Count - 1; i >= 0; i--)
            {
                if (_packageList.Items[i] is string item && string.Equals(item, package, StringComparison.Ordinal))
                    _packageList.Items.RemoveAt(i);
            }
        }
        finally
        {
            _refreshingPackages = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _installCts?.Cancel();
            _installCts?.Dispose();
        }
        base.Dispose(disposing);
    }
}
