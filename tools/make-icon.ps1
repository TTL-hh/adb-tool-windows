# Tạo tệp Assets/app.ico (nhiều kích thước, nén PNG) cho ADB Tool.
# Chạy: powershell -ExecutionPolicy Bypass -File tools/make-icon.ps1
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

$outDir = Join-Path $PSScriptRoot '..\src\AdbTool.App\Assets'
New-Item -ItemType Directory -Force $outDir | Out-Null
$outFile = Join-Path $outDir 'app.ico'

function New-RoundedPath([System.Drawing.RectangleF]$rect, [single]$radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($radius * 2, [Math]::Min($rect.Width, $rect.Height))
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconPng([int]$size) {
    $scale = $size / 64.0
    $bmp = New-Object System.Drawing.Bitmap($size, $size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.ScaleTransform([single]$scale, [single]$scale)

    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, 0)),
        (New-Object System.Drawing.PointF(64, 64)),
        [System.Drawing.Color]::FromArgb(84, 158, 255),
        [System.Drawing.Color]::FromArgb(40, 92, 214))
    $bgPath = New-RoundedPath (New-Object System.Drawing.RectangleF(2, 2, 60, 60)) 14
    $g.FillPath($bg, $bgPath)

    $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $bodyPath = New-RoundedPath (New-Object System.Drawing.RectangleF(21, 11, 22, 42)) 5
    $g.FillPath($white, $bodyPath)

    $screenBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(44, 104, 222))
    $screenPath = New-RoundedPath (New-Object System.Drawing.RectangleF(24.5, 16, 15, 28)) 2
    $g.FillPath($screenBrush, $screenPath)

    $g.FillEllipse($white, [single]29.5, [single]46.5, [single]5, [single]5)

    $linkPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 255, 255, 255), 2.6)
    $linkPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $linkPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawArc($linkPen, [single]36.5, [single]21, [single]16, [single]16, [single]-60, [single]120)
    $g.DrawArc($linkPen, [single]36.5, [single]29, [single]22, [single]22, [single]-55, [single]110)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return $ms.ToArray()
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = New-Object 'System.Collections.Generic.List[byte[]]'
foreach ($s in $sizes) {
    [byte[]]$bytes = New-IconPng $s
    $images.Add($bytes)
}

$fs = [System.IO.File]::Create($outFile)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)                 # reserved
$bw.Write([UInt16]1)                 # type: icon
$bw.Write([UInt16]$sizes.Count)      # number of images
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $data = $images[$i]
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]0)               # palette
    $bw.Write([byte]0)               # reserved
    $bw.Write([UInt16]1)             # planes
    $bw.Write([UInt16]32)            # bpp
    $bw.Write([UInt32]$data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($data in $images) { $bw.Write($data) }
$bw.Dispose()
$fs.Dispose()

Write-Output "Đã tạo $outFile ($((Get-Item $outFile).Length) byte)"
