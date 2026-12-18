# ADB Tool — Quản lý điện thoại Android qua ADB

Ứng dụng Windows (C# WinForms, .NET 8) giúp quản lý điện thoại Android qua `adb.exe`: kết nối USB hoặc ADB không dây, xem thông tin thiết bị, cài APK, gỡ ứng dụng, chụp màn hình, chuyển tệp hai chiều, chạy lệnh `adb shell` và xem nhật ký lệnh.

Giao diện tối, tiếng Việt, không cần thư viện NuGet ngoài. Toàn bộ thao tác đi qua `adb.exe` có sẵn trên máy — ứng dụng không gửi dữ liệu đi đâu và không cần quyền root.

## Tải và chạy

Tải bản dựng sẵn tại mục **[Releases](https://github.com/TTL-hh/adb-tool-windows/releases)** của kho mã này:

| Bản | Tệp | Yêu cầu |
| --- | --- | --- |
| Standalone (1 tệp, ~138 MB) | `AdbTool-standalone-win-x64.zip` → giải nén lấy `AdbTool.exe` | Không cần cài thêm gì, chép sang máy Windows x64 khác là chạy |
| Tự build (gọn nhẹ, ~0,5 MB) | `dist\AdbTool\AdbTool.exe` sau khi publish | Máy cần cài .NET 8 Desktop Runtime (máy đã có .NET SDK 8 thì chạy được ngay) |

Hoặc clone mã nguồn rồi tự build theo hướng dẫn ở mục [Build từ mã nguồn](#build-từ-mã-nguồn):

```powershell
git clone https://github.com/TTL-hh/adb-tool-windows.git
cd adb-tool-windows
```

Ứng dụng cũng tự tìm `adb.exe` (trong PATH, vị trí cài phổ biến, gói WinGet `Google.PlatformTools`). Nếu chưa có adb, mở PowerShell và chạy:

```powershell
winget install Google.PlatformTools
```

hoặc tải **Android SDK Platform-Tools** từ trang Android Developers, giải nén rồi vào mục **Kết nối → ADB trên máy tính → Chọn tệp...** để trỏ tới `adb.exe`.

## Các trang và tính năng

- **Tổng quan**: thông tin thiết bị đang chọn (hãng/model, Android/API/ABI, pin, bộ nhớ trong, độ phân giải màn hình, IP Wi-Fi) và các thao tác nhanh (chụp màn hình, cài ứng dụng, kết nối không dây, khởi động lại). Khi chưa có thiết bị, trang hiển thị hướng dẫn thay vì bảng thông tin.
- **Kết nối**:
  - Danh sách thiết bị ADB đang thấy (tên, serial, trạng thái, USB/Wi-Fi) — chọn một dòng để chuyển thiết bị đang dùng.
  - **Ghép đôi ADB không dây (Android 11+)**: nhập IP điện thoại, cổng ghép đôi và mã 6 số. Ghép đôi thành công, app tự điền sẵn `IP:` vào ô kết nối; chỉ cần thêm cổng kết nối đang hiển thị trên điện thoại rồi bấm **Kết nối**.
  - **Ngắt kết nối** (theo địa chỉ trong ô kết nối hoặc thiết bị Wi-Fi đang chọn) và **Ngắt tất cả Wi-Fi**.
  - **Bật ADB qua Wi-Fi nhanh** (khi đang cắm cáp USB và điện thoại đã bật Wi-Fi): lấy IP Wi-Fi, chạy `adb tcpip <cổng>` (mặc định 5555), rồi tự động `adb connect IP:cổng` để có thể rút cáp.
  - **ADB trên máy tính**: xem đường dẫn/phiên bản adb, chọn `adb.exe` thủ công hoặc bấm **Tự động tìm**.
- **Cài ứng dụng**:
  - Chọn một hoặc nhiều tệp `.apk` (hỗ trợ kéo thả vào danh sách), tuỳ chọn **Ghi đè bản cũ (-r)** và **Cho phép hạ cấp (-d)**.
  - Cài lần lượt từng tệp, có thanh tiến trình bận và nút **Dừng**; tệp cài thành công tự bị bỏ khỏi danh sách; tệp lỗi được giữ lại kèm lý do dễ hiểu (chưa cấp quyền, hết dung lượng, xung đột chữ ký, tệp hỏng...).
  - **Gỡ ứng dụng**: nhập tên gói hoặc bấm **Tải danh sách ứng dụng** (`pm list packages -3`) rồi chọn ứng dụng bên thứ ba trong danh sách để điền tên gói; có hộp thoại xác nhận trước khi gỡ.
- **Chụp màn hình**: chọn thư mục lưu (mặc định `%USERPROFILE%\Pictures\AdbTool`), bấm **Chụp màn hình**. Ảnh lưu thành `screenshot_yyyyMMdd_HHmmss.png` (không ghi đè ảnh cũ), xem trước ngay trong app; tuỳ chọn **Mở ảnh sau khi chụp** (mặc định bật) và nút **Mở thư mục**. Ảnh lấy trực tiếp từ `adb exec-out screencap -p` nên giữ nguyên độ phân giải gốc.
- **Chuyển tệp**:
  - **Push**: chọn/kéo thả nhiều tệp rồi đẩy vào thư mục có sẵn trên điện thoại (mặc định `/sdcard/Download`). Tệp đích phải nằm trong thư mục đã tồn tại.
  - **Pull**: nhập đường dẫn tệp/thư mục trên điện thoại (bắt đầu bằng `/`), chọn thư mục lưu trên máy tính rồi bấm **Tải về máy**.
- **Lệnh shell**: chip lệnh nhanh (pin, `df -h`, ứng dụng bên thứ ba, độ phân giải, phiên bản Android, hãng & model, IP Wi-Fi) và 3 lệnh nguy hiểm có hộp thoại xác nhận (`reboot`, `reboot recovery`, `reboot bootloader`). Có thể gõ lệnh tuỳ ý rồi nhấn Enter, dùng phím ↑/↓ để lùi/tiến lịch sử lệnh, **Dừng** (hoặc Esc) để huỷ lệnh đang chạy. Lệnh tự dừng sau 30 giây. Kết quả hiển thị trong khung console, dòng lệnh tô màu xanh, thông báo lỗi/cảnh báo tô màu đỏ/vàng.
- **Nhật ký**: ghi tự động mọi lệnh adb (kèm thời gian và kết quả, kể cả lệnh do app tự chạy), giữ tối đa 3.000 mục gần nhất; có nút **Sao chép** và **Xóa nhật ký**.

Trên thanh tiêu đề có nút chọn thiết bị (bấm để mở menu các thiết bị đang kết nối) và nút **Làm mới**. Danh sách thiết bị tự cập nhật mỗi 2,5 giây; khi cắm/rút hoặc đổi trạng thái, app ghi nhật ký và cập nhật trạng thái ở thanh dưới cùng.

Tham số dòng lệnh (không bắt buộc): `AdbTool.exe --page=overview|connect|install|screenshot|files|shell|log` để mở thẳng một trang.

## Hướng dẫn bật Gỡ lỗi USB

1. Trên điện thoại: **Cài đặt → Giới thiệu điện thoại** (hoặc *Thông tin điện thoại*) → bấm **Số bản dựng** 7 lần để mở **Tùy chọn nhà phát triển**.
2. Vào **Cài đặt → Tùy chọn nhà phát triển** → bật **Gỡ lỗi USB**.
3. Cắm cáp USB vào máy tính. Trên điện thoại hiện hộp thoại **Cho phép gỡ lỗi USB?** → chọn **Cho phép** (nên tick *Luôn cho phép từ máy tính này*).
4. Nếu app báo thiết bị **Chưa cấp quyền**: mở khoá điện thoại, chọn Cho phép trong hộp thoại; nếu không thấy hộp thoại, vào Tùy chọn nhà phát triển → **Thu hồi ủy quyền gỡ lỗi USB** rồi rút/cắm lại cáp.
5. Một số hãng (Xiaomi/MIUI, Oppo, Realme...) cần bật thêm **Cài đặt qua USB** và **Gỡ lỗi USB (Cài đặt bảo mật)** trong Tùy chọn nhà phát triển. Trên một số máy, khi cắm cáp phải chọn chế độ USB **Truyền tệp (MTP)** thay vì *Chỉ sạc*.

App cũng hiển thị hướng dẫn tương ứng khi thiết bị ở trạng thái `unauthorized` (chưa cấp quyền) hoặc `offline` (ngoại tuyến).

## Hướng dẫn kết nối ADB không dây

**Cách 1 — Ghép đôi bằng mã (Android 11 trở lên):**

1. Điện thoại và máy tính cùng kết nối một mạng Wi-Fi.
2. Trên điện thoại: **Tùy chọn nhà phát triển → Gỡ lỗi không dây** → bật **Gỡ lỗi không dây** → chọn **Ghép đôi thiết bị bằng mã**. Màn hình hiện địa chỉ dạng `IP:cổng` và mã 6 số.
3. Trong app, mở mục **Kết nối**, nhập IP, cổng ghép đôi và mã 6 số vào thẻ *Kết nối ADB không dây* → bấm **Ghép đôi**.
4. Quay lại màn hình **Gỡ lỗi không dây** trên điện thoại để xem **IP và cổng** kết nối (cổng này khác cổng ghép đôi). App đã điền sẵn `IP:` — chỉ cần gõ thêm cổng rồi bấm **Kết nối**. Khi thành công, thiết bị xuất hiện trong danh sách với kiểu **Wi-Fi**.

**Cách 2 — Bật nhanh khi đang cắm USB:**

1. Cắm cáp USB, xác nhận thiết bị đang **Trực tuyến** và đã bật Wi-Fi.
2. Trong app, mục **Kết nối → Bật ADB qua Wi-Fi nhanh**, giữ cổng 5555 (hoặc cổng khác) rồi bấm **Bật & kết nối Wi-Fi**.
3. App tự lấy IP Wi-Fi của điện thoại, chạy `adb tcpip 5555`, chờ một chút rồi `adb connect IP:5555`. Khi báo thành công, có thể rút cáp USB.

**Lưu ý:**
- Cổng ghép đôi và cổng kết nối là hai cổng khác nhau.
- Android 10 trở xuống không có mục *Gỡ lỗi không dây*: dùng Cách 2 với cổng 5555 khi máy đang cắm USB (một số máy cũ cần bật *Gỡ lỗi USB* và có thể cần `adb tcpip 5555` rồi `adb connect IP:5555`).
- Khi đổi mạng Wi-Fi hoặc khởi động lại điện thoại, địa chỉ/cổng có thể thay đổi — ghép đôi/kết nối lại.

## Vị trí tệp và thiết lập

| Thành phần | Vị trí |
| --- | --- |
| Thiết lập (thư mục ảnh, đường dẫn adb đã chọn, địa chỉ/cổng gần nhất, thư mục push/pull gần nhất...) | `%APPDATA%\AdbTool\settings.json` |
| Ảnh chụp màn hình mặc định | `%USERPROFILE%\Pictures\AdbTool` |
| Nhật ký lỗi (nếu app gặp sự cố không mong muốn) | `%APPDATA%\AdbTool\crash.log` |

Thiết lập được lưu tự động mỗi khi thay đổi và khi đóng app.

## Build từ mã nguồn

Yêu cầu: .NET SDK 8 trở lên. Chạy trong thư mục gốc dự án (sau khi clone):

```powershell
# Build toàn bộ solution (Core + App + Tests)
dotnet build AdbTool.sln

# Chạy app từ mã nguồn
dotnet run --project src/AdbTool.App

# Chạy bộ kiểm thử (139 kiểm tra: parser, settings, locator, gọi adb thật)
dotnet run --project tests/AdbTool.Tests

# Publish bản nhẹ (cần .NET 8 Desktop Runtime trên máy đích)
dotnet publish src/AdbTool.App/AdbTool.App.csproj -c Release -r win-x64 --self-contained false -o dist\AdbTool

# Publish bản standalone 1 tệp (không cần cài .NET)
dotnet publish src/AdbTool.App/AdbTool.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist\AdbTool-standalone
```

Tạo lại icon (`src\AdbTool.App\Assets\app.ico`) nếu cần:

```powershell
powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
```

### Cấu trúc mã nguồn

```
adb-tool-windows
├─ AdbTool.sln
├─ src
│  ├─ AdbTool.Core            # Lớp nghiệp vụ, không phụ thuộc WinForms
│  │  ├─ AdbClient.cs         # Chạy adb.exe bất đồng bộ: timeout, huỷ, ghi log lệnh
│  │  ├─ AdbParsers.cs        # Phân tích output adb & hàm thuần (devices, getprop, pin, df, wm size, IP, package, kết quả cài/ghép đôi/kết nối...)
│  │  ├─ AdbModels.cs         # AdbDevice, AdbResult, ScreenshotResult, BatteryInfo, StorageInfo, DeviceDetails...
│  │  ├─ AdbLocator.cs        # Tự tìm adb.exe (đã chọn → PATH → vị trí phổ biến → WinGet)
│  │  └─ AppSettings.cs       # Đọc/ghi %APPDATA%\AdbTool\settings.json
│  └─ AdbTool.App             # Ứng dụng WinForms (net8.0-windows, AssemblyName: AdbTool)
│     ├─ Program.cs           # Điểm vào, bắt lỗi toàn cục, tham số --page=
│     ├─ MainForm.cs          # Khung app: sidebar, header, thanh trạng thái, poll thiết bị, log
│     ├─ Theme.cs             # Bảng màu & font giao diện tối
│     ├─ Controls.cs          # Control tự vẽ: nút bo góc, nav, checkbox, ListView tối, nhãn cắt đuôi, LineBar, BusyBar, EmptyState, menu tối...
│     ├─ AppIcon.cs           # Tạo icon cửa sổ lúc chạy
│     ├─ Assets/app.ico       # Icon của tệp .exe
│     └─ Pages/               # OverviewPage, ConnectPage, InstallPage, ScreenshotPage, FilesPage, ShellPage, LogPage
├─ tests/AdbTool.Tests        # Bộ kiểm thử console tự viết (không dùng xUnit/NUnit)
├─ tools/make-icon.ps1        # Script tạo icon nhiều kích thước
├─ .gitignore
└─ README.md
```

## Giới hạn và lưu ý

- Điện thoại phải bật sẵn **Gỡ lỗi USB** (hoặc **Gỡ lỗi không dây**) và đã cấp quyền cho máy tính; app không root, không mở khoá màn hình, không vượt qua xác nhận trên điện thoại.
- **Push** yêu cầu thư mục đích trên điện thoại đã tồn tại (app không tự tạo thư mục); **Pull** chỉ nhận đường dẫn tuyệt đối bắt đầu bằng `/`.
- **Lệnh shell** có giới hạn 30 giây và không hỗ trợ chương trình chờ nhập liệu tương tác (ví dụ `su` đang hỏi mật khẩu) hay lệnh chạy vô hạn (`top`, `logcat` liên tục) — hãy thêm tham số để lệnh tự kết thúc (ví dụ `logcat -d -t 200`).
- **Cài APK** dùng `adb install` cho tệp APK đơn; không hỗ trợ bộ tệp split APK / `.apks` / `.xapk`. Với Android thấp hoặc một số hãng, cần bật thêm *Cài đặt qua USB*.
- Tệp nhật ký trong app chỉ lưu trong bộ nhớ phiên làm việc hiện tại (tối đa 3.000 mục, không ghi ra đĩa); lỗi nghiêm trọng mới được ghi vào `crash.log`.
- Bản standalone nặng ~138 MB vì đóng gói kèm .NET runtime; bản thường nhẹ nhưng cần .NET 8 Desktop Runtime.
- Ứng dụng chưa được ký số nên khi chép sang máy khác, Windows SmartScreen có thể hiện cảnh báo — chọn *More info → Run anyway*.
