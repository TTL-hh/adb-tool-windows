namespace AdbTool.App.Pages;

/// <summary>Lớp cơ sở cho các trang nội dung bên phải thanh điều hướng.</summary>
internal abstract class PageBase : Panel
{
    protected MainForm Host { get; }

    public abstract string Title { get; }
    public abstract string Subtitle { get; }

    protected PageBase(MainForm host)
    {
        Host = host;
        Dock = DockStyle.Fill;
        BackColor = Theme.Bg;
        Visible = false;
        DoubleBuffered = true;
    }

    /// <summary>Gọi mỗi khi trang được hiển thị.</summary>
    public virtual Task ActivateAsync() => Task.CompletedTask;

    /// <summary>Gọi khi danh sách thiết bị thay đổi (cắm/rút, đổi trạng thái).</summary>
    public virtual void OnDevicesChanged() { }

    /// <summary>Gọi khi thiết bị đang chọn thay đổi.</summary>
    public virtual void OnCurrentDeviceChanged() { }

    /// <summary>Kiểm tra đã có thiết bị trực tuyến chưa; nếu chưa thì báo trạng thái và trả về false.</summary>
    protected bool RequireOnlineDevice(out string serial)
    {
        serial = Host.DeviceSerial ?? "";
        if (Host.HasOnlineDevice) return true;

        var message = Host.CurrentDevice is null
            ? "Chưa có thiết bị nào được kết nối. Cắm cáp USB hoặc kết nối ADB không dây trước."
            : $"Thiết bị {Host.CurrentDevice.DisplayName} chưa sẵn sàng ({Host.CurrentDevice.StateLabel}).";
        Host.SetStatus(message, StatusKind.Warning);
        return false;
    }

    /// <summary>Kiểm tra đã có adb.exe chưa; nếu chưa thì báo trạng thái và trả về false.</summary>
    protected bool RequireAdb()
    {
        if (Host.Adb.HasAdb) return true;
        Host.SetStatus("Chưa tìm thấy adb.exe — vào mục Kết nối để chọn đường dẫn.", StatusKind.Error);
        return false;
    }
}
