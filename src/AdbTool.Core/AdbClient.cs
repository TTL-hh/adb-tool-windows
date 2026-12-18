using System.Diagnostics;
using System.Text;

namespace AdbTool.Core;

/// <summary>
/// Lớp gọi adb.exe. Không phụ thuộc giao diện; mọi lệnh đều bất đồng bộ, có timeout và hủy được.
/// </summary>
public sealed class AdbClient
{
    public string AdbPath { get; set; }

    /// <summary>Phát sinh sau mỗi lệnh (nếu bật ghi log) để giao diện ghi vào nhật ký.</summary>
    public event Action<string, AdbResult>? CommandLogged;

    public AdbClient(string? adbPath = null)
    {
        AdbPath = adbPath ?? "";
    }

    public bool HasAdb => !string.IsNullOrWhiteSpace(AdbPath) && File.Exists(AdbPath);

    /// <summary>Chuỗi mô tả lệnh để hiển thị (không dùng để chạy).</summary>
    public static string QuoteForDisplay(string arg) =>
        arg.Length == 0 || arg.Any(char.IsWhiteSpace) ? "\"" + arg.Replace("\"", "\\\"") + "\"" : arg;

    private AdbResult MissingAdb() =>
        new(-1, "", "Không tìm thấy adb.exe. Hãy chọn đúng đường dẫn adb trong mục Kết nối.", false);

    /// <summary>Chạy một lệnh adb và trả về kết quả văn bản.</summary>
    public async Task<AdbResult> RunAsync(string[] args, int timeoutMs = 30000, CancellationToken ct = default, bool log = true)
    {
        if (!HasAdb) return MissingAdb();

        var commandText = "adb " + string.Join(" ", args.Select(QuoteForDisplay));
        AdbResult result;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = AdbPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            foreach (var arg in args) psi.ArgumentList.Add(arg);

            using var process = new Process { StartInfo = psi };
            process.Start();

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();

            var timedOut = false;
            var canceled = false;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (timeoutMs > 0) cts.CancelAfter(timeoutMs);

            try
            {
                await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                canceled = ct.IsCancellationRequested;
                timedOut = !canceled;
                TryKill(process);
                try { await process.WaitForExitAsync().ConfigureAwait(false); } catch { /* tiến trình có thể đã thoát */ }
            }

            var stdout = await SafeAwait(stdoutTask).ConfigureAwait(false);
            var stderr = await SafeAwait(stderrTask).ConfigureAwait(false);
            var exitCode = -1;
            try { if (process.HasExited) exitCode = process.ExitCode; } catch { /* bỏ qua */ }

            result = new AdbResult(exitCode, stdout, stderr, timedOut, canceled);
        }
        catch (Exception ex)
        {
            result = new AdbResult(-1, "", ex.Message, false);
        }

        if (log) CommandLogged?.Invoke(commandText, result);
        return result;
    }

    public Task<AdbResult> RunAsync(IEnumerable<string> args, int timeoutMs = 30000, CancellationToken ct = default, bool log = true) =>
        RunAsync(args.ToArray(), timeoutMs, ct, log);

    /// <summary>Liệt kê thiết bị (`adb devices -l`). Mặc định không ghi nhật ký để tránh nhiễu khi tự động làm mới.</summary>
    public Task<AdbResult> DevicesAsync(bool log = false) =>
        RunAsync(new[] { "devices", "-l" }, 8000, default, log);

    public Task<AdbResult> VersionAsync(bool log = false) =>
        RunAsync(new[] { "version" }, 8000, default, log);

    public Task<AdbResult> PairAsync(string endpoint, string code, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "pair", endpoint, code }, 20000, ct, log);

    public Task<AdbResult> ConnectAsync(string endpoint, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "connect", endpoint }, 15000, ct, log);

    public Task<AdbResult> DisconnectAsync(string? endpoint = null, CancellationToken ct = default, bool log = true) =>
        endpoint is null
            ? RunAsync(new[] { "disconnect" }, 15000, ct, log)
            : RunAsync(new[] { "disconnect", endpoint }, 15000, ct, log);

    public Task<AdbResult> TcpipAsync(string serial, int port = 5555, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "-s", serial, "tcpip", port.ToString() }, 15000, ct, log);

    public Task<AdbResult> RebootAsync(string serial, string mode = "", CancellationToken ct = default, bool log = true)
    {
        var args = new List<string> { "-s", serial, "reboot" };
        if (!string.IsNullOrWhiteSpace(mode)) args.Add(mode);
        return RunAsync(args, 15000, ct, log);
    }

    public Task<AdbResult> ShellAsync(string serial, string command, int timeoutMs = 30000, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "-s", serial, "shell", command }, timeoutMs, ct, log);

    public Task<AdbResult> InstallAsync(string serial, string apkPath, bool replace = true, bool allowDowngrade = false, CancellationToken ct = default, bool log = true)
    {
        var args = new List<string> { "-s", serial, "install" };
        if (replace) args.Add("-r");
        if (allowDowngrade) args.Add("-d");
        args.Add(apkPath);
        return RunAsync(args, 300000, ct, log);
    }

    public Task<AdbResult> UninstallAsync(string serial, string packageName, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "-s", serial, "uninstall", packageName }, 120000, ct, log);

    public Task<AdbResult> PushAsync(string serial, string localPath, string remotePath, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "-s", serial, "push", localPath, remotePath }, 600000, ct, log);

    public Task<AdbResult> PullAsync(string serial, string remotePath, string localPath, CancellationToken ct = default, bool log = true) =>
        RunAsync(new[] { "-s", serial, "pull", remotePath, localPath }, 600000, ct, log);

    /// <summary>Chụp màn hình bằng `adb exec-out screencap -p` và nhận dữ liệu PNG nhị phân.</summary>
    public async Task<ScreenshotResult> CaptureScreenshotAsync(string serial, int timeoutMs = 20000, CancellationToken ct = default, bool log = true)
    {
        if (!HasAdb) return new ScreenshotResult(Array.Empty<byte>(), MissingAdb().StdErr, -1, false);

        var commandText = $"adb -s {QuoteForDisplay(serial)} exec-out screencap -p";
        ScreenshotResult result;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = AdbPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardErrorEncoding = Encoding.UTF8,
            };
            psi.ArgumentList.Add("-s");
            psi.ArgumentList.Add(serial);
            psi.ArgumentList.Add("exec-out");
            psi.ArgumentList.Add("screencap");
            psi.ArgumentList.Add("-p");

            using var process = new Process { StartInfo = psi };
            process.Start();

            var stderrTask = process.StandardError.ReadToEndAsync();
            using var buffer = new MemoryStream(512 * 1024);
            var timedOut = false;
            var canceled = false;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (timeoutMs > 0) cts.CancelAfter(timeoutMs);

            try
            {
                await process.StandardOutput.BaseStream.CopyToAsync(buffer, cts.Token).ConfigureAwait(false);
                await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                canceled = ct.IsCancellationRequested;
                timedOut = !canceled;
                TryKill(process);
                try { await process.WaitForExitAsync().ConfigureAwait(false); } catch { /* bỏ qua */ }
            }

            var stderr = await SafeAwait(stderrTask).ConfigureAwait(false);
            var exitCode = -1;
            try { if (process.HasExited) exitCode = process.ExitCode; } catch { /* bỏ qua */ }

            result = new ScreenshotResult(buffer.ToArray(), stderr, exitCode, timedOut, canceled);
        }
        catch (Exception ex)
        {
            result = new ScreenshotResult(Array.Empty<byte>(), ex.Message, -1, false);
        }

        if (log)
        {
            var note = result.Success ? $"Đã nhận {result.Data.Length:N0} byte ảnh PNG." : result.FailMessage;
            CommandLogged?.Invoke(commandText, new AdbResult(result.ExitCode, result.Success ? note : "", result.Success ? "" : note, result.TimedOut, result.Canceled));
        }
        return result;
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch
        {
            try { process.Kill(); } catch { /* bỏ qua */ }
        }
    }

    private static async Task<string> SafeAwait(Task<string> task)
    {
        try { return await task.ConfigureAwait(false); }
        catch { return ""; }
    }
}
