using System.Drawing;
using System.Drawing.Drawing2D;

namespace AdbTool.App;

/// <summary>Hàm tạo control và tiện ích dùng chung.</summary>
internal static class Ui
{
    public static Label Label(string text, Font font, Color color, bool autoSize = true) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoSize = autoSize,
        UseMnemonic = false,
    };

    public static Label Caption(string text) => Label(text, Theme.Small, Theme.Muted);

    /// <summary>Nhãn nhiều dòng (tự xuống dòng theo chiều rộng).</summary>
    public static Label Note(string text = "", Color? color = null) => new()
    {
        Text = text,
        Font = Theme.Base,
        ForeColor = color ?? Theme.Muted,
        BackColor = Color.Transparent,
        AutoSize = false,
        UseMnemonic = false,
    };

    public static TextBox Input(string text = "", string placeholder = "") => new()
    {
        Text = text,
        PlaceholderText = placeholder,
        Font = Theme.Base,
        BackColor = Theme.Input,
        ForeColor = Theme.Text,
        BorderStyle = BorderStyle.FixedSingle,
        AutoSize = false,
        Height = 32,
    };

    public static CheckBox Check(string text, bool isChecked = false) => new DarkCheckBox
    {
        Text = text,
        Checked = isChecked,
    };

    /// <summary>Tạo nút bo góc; nếu width = 0 thì tự tính theo nội dung.</summary>
    public static RoundedButton Button(string text, ButtonStyle style = ButtonStyle.Secondary, int width = 0)
    {
        var button = new RoundedButton { Text = text, Font = Theme.Base, Height = 34 };
        switch (style)
        {
            case ButtonStyle.Primary:
                button.BackColor = Theme.Accent;
                button.ForeColor = Color.White;
                button.HoverColor = Color.FromArgb(90, 158, 255);
                button.PressedColor = Color.FromArgb(48, 118, 230);
                break;
            case ButtonStyle.Danger:
                button.BackColor = Theme.DangerSoft;
                button.ForeColor = Theme.Danger;
                button.BorderColor = Color.FromArgb(96, 49, 57);
                button.HoverColor = Color.FromArgb(76, 38, 45);
                button.PressedColor = Color.FromArgb(52, 27, 33);
                break;
            default:
                button.BackColor = Color.FromArgb(33, 42, 58);
                button.ForeColor = Theme.Text;
                button.BorderColor = Theme.Border;
                button.HoverColor = Color.FromArgb(43, 54, 74);
                button.PressedColor = Color.FromArgb(27, 35, 49);
                break;
        }

        if (width > 0)
        {
            button.Width = width;
        }
        else
        {
            var measured = TextRenderer.MeasureText(text, Theme.Base).Width;
            button.Width = measured + 32;
        }
        return button;
    }

    /// <summary>Nút nhỏ dạng viên thuốc cho các lệnh nhanh.</summary>
    public static RoundedButton Chip(string text, bool danger = false)
    {
        var button = Button(text, danger ? ButtonStyle.Danger : ButtonStyle.Secondary);
        button.Font = Theme.Small;
        button.Height = 30;
        button.Padding = new Padding(10, 0, 10, 0);
        button.Radius = 15;
        button.Width = TextRenderer.MeasureText(text, Theme.Small).Width + 24;
        button.Margin = new Padding(0, 0, 8, 8);
        return button;
    }

    /// <summary>Thẻ nền bo góc, cao cố định; trải rộng theo chiều ngang.</summary>
    public static RoundedPanel Card(int height, int padding = 20) => new()
    {
        Height = height,
        Padding = new Padding(padding),
        Margin = new Padding(0, 0, 0, 14),
        CornerRadius = 12,
        BackColor = Theme.Card,
        BorderColor = Theme.BorderSoft,
        Dock = DockStyle.Fill,
    };

    /// <summary>Gốc cho trang cuộn dọc: các thẻ xếp chồng, tự giãn theo chiều rộng.</summary>
    public static TableLayoutPanel ScrollRoot()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 0,
            BackColor = Theme.Bg,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 4, 10),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        return root;
    }

    /// <summary>Thêm một hàng AutoSize vào ScrollRoot.</summary>
    public static void AddRow(TableLayoutPanel root, Control child)
    {
        var index = root.RowCount;
        root.RowCount = index + 1;
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(child, 0, index);
    }

    /// <summary>Cho control trải rộng theo thẻ: cách trái <paramref name="left"/>, cách phải <paramref name="right"/>.</summary>
    public static void Stretch(Control control, Control card, int left, int right = 20)
    {
        void Apply() => control.Width = Math.Max(20, card.ClientSize.Width - left - right);
        card.Resize += (_, _) => Apply();
        Apply();
    }

    public static void ConfirmAndRun(Control owner, string title, string message, Action onYes)
    {
        var result = MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (result == DialogResult.Yes) onYes();
    }
}

internal static class Shape
{
    public static GraphicsPath RoundRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        if (rect.Width <= 0 || rect.Height <= 0) return path;
        var diameter = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (diameter <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }
        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color Blend(Color a, Color b, float amountOfB)
    {
        amountOfB = Math.Clamp(amountOfB, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * amountOfB),
            (int)(a.R + (b.R - a.R) * amountOfB),
            (int)(a.G + (b.G - a.G) * amountOfB),
            (int)(a.B + (b.B - a.B) * amountOfB));
    }
}

/// <summary>Panel nền bo góc có viền mảnh.</summary>
internal sealed class RoundedPanel : Panel
{
    private Color _borderColor = Theme.BorderSoft;

    public int CornerRadius { get; set; } = 12;

    public Color BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public RoundedPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        DoubleBuffered = true;
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        UpdateRegion();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateRegion();
    }

    private void UpdateRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = Shape.RoundRect(new RectangleF(0, 0, Width, Height), CornerRadius);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_borderColor.A == 0) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Shape.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), CornerRadius);
        using var pen = new Pen(_borderColor, 1f);
        e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>Nút bo góc tự vẽ (đổi màu khi hover/nhấn/vô hiệu hóa).</summary>
internal sealed class RoundedButton : Button
{
    private bool _hover;
    private bool _down;

    public int Radius { get; set; } = 8;
    public Color HoverColor { get; set; } = Theme.Border;
    public Color PressedColor { get; set; } = Theme.Bg;
    public Color BorderColor { get; set; } = Color.Transparent;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.Base;
        ForeColor = Theme.Text;
        BackColor = Color.FromArgb(33, 42, 58);
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        TabStop = true;
        Height = 34;
        Padding = new Padding(12, 0, 12, 0);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _down = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left)
        {
            _down = true;
            Invalidate();
        }
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _down = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var parentColor = Parent?.BackColor ?? Theme.Bg;
        g.Clear(parentColor);

        var back = Enabled
            ? (_down ? PressedColor : _hover ? HoverColor : BackColor)
            : Shape.Blend(BackColor, parentColor, 0.55f);

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Shape.RoundRect(rect, Radius);
        using (var brush = new SolidBrush(back)) g.FillPath(brush, path);
        if (BorderColor.A > 0)
        {
            using var pen = new Pen(Enabled ? BorderColor : Shape.Blend(BorderColor, parentColor, 0.55f), 1f);
            g.DrawPath(pen, path);
        }

        var fore = Enabled ? ForeColor : Shape.Blend(ForeColor, parentColor, 0.55f);
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        var textRect = new Rectangle(Padding.Left, 0, Math.Max(0, Width - Padding.Horizontal), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, fore, flags);

        if (Focused && ShowFocusCues)
        {
            using var focusPath = Shape.RoundRect(new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f), Math.Max(2f, Radius - 2f));
            using var focusPen = new Pen(Color.FromArgb(170, Theme.Text), 1f) { DashStyle = DashStyle.Dot };
            g.DrawPath(focusPen, focusPath);
        }
    }
}

/// <summary>Nút điều hướng ở thanh bên.</summary>
internal sealed class NavButton : Button
{
    private bool _hover;

    public bool Active { get; set; }

    public NavButton(string text)
    {
        Text = text;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = Theme.Sidebar;
        Cursor = Cursors.Hand;
        TabStop = true;
        Height = 42;
        Width = 204;
        Margin = new Padding(0, 3, 0, 3);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sidebar);

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Shape.RoundRect(rect, 9f);
        if (Active)
        {
            using var fill = new SolidBrush(Theme.AccentSoft);
            g.FillPath(fill, path);
            using var bar = new SolidBrush(Theme.Accent);
            using var barPath = Shape.RoundRect(new RectangleF(0f, (Height - 20f) / 2f, 3.5f, 20f), 1.75f);
            g.FillPath(bar, barPath);
        }
        else if (_hover)
        {
            using var fill = new SolidBrush(Color.FromArgb(26, 33, 46));
            g.FillPath(fill, path);
        }

        var font = Active ? Theme.NavActive : Theme.Nav;
        var fore = Active ? Theme.Text : _hover ? Theme.Text : Theme.Muted;
        var textRect = new Rectangle(20, 0, Math.Max(0, Width - 30), Height);
        TextRenderer.DrawText(g, Text, font, textRect, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Nhãn một dòng, tự cắt đuôi bằng dấu “…” khi không đủ chỗ (không bao giờ xuống dòng).</summary>
internal sealed class EllipsisLabel : Control
{
    public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleLeft;

    public EllipsisLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Base;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        Invalidate();
        base.OnTextChanged(e);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        Invalidate();
        base.OnFontChanged(e);
    }

    protected override void OnForeColorChanged(EventArgs e)
    {
        Invalidate();
        base.OnForeColorChanged(e);
    }

    protected override void OnBackColorChanged(EventArgs e)
    {
        Invalidate();
        base.OnBackColorChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        if (string.IsNullOrEmpty(Text)) return;

        var flags = TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
        flags |= TextAlign switch
        {
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => TextFormatFlags.Right,
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Left,
        };
        var rect = new Rectangle(Padding.Left, 0, Math.Max(0, Width - Padding.Horizontal), Height);
        TextRenderer.DrawText(g, Text, Font, rect, ForeColor, flags);
    }
}

/// <summary>CheckBox tự vẽ theo giao diện tối: ô vuông bo nhẹ, nền xanh và dấu tích trắng khi chọn.</summary>
internal sealed class DarkCheckBox : CheckBox
{
    private const int BoxSize = 17;
    private bool _hover;

    public DarkCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = true;
        Font = Theme.Base;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
        UseMnemonic = false;
        Height = BoxSize + 7;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var measured = TextRenderer.MeasureText(Text ?? "", Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix);
        return new Size(BoxSize + 8 + measured.Width + 2, BoxSize + 7);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var parentColor = Parent?.BackColor ?? Theme.Bg;
        g.Clear(parentColor);

        var y = Math.Max(0, (Height - BoxSize) / 2);
        var boxRect = new RectangleF(1f, y + 0.5f, BoxSize - 1f, BoxSize - 1f);
        using var boxPath = Shape.RoundRect(boxRect, 4f);

        var fill = Checked
            ? Theme.Accent
            : _hover ? Shape.Blend(Theme.Input, Theme.Accent, 0.16f) : Theme.Input;
        if (!Enabled) fill = Shape.Blend(fill, parentColor, 0.55f);
        using (var brush = new SolidBrush(fill)) g.FillPath(brush, boxPath);

        var border = Checked ? Theme.Accent : _hover ? Theme.Accent : Theme.Border;
        if (!Enabled) border = Shape.Blend(border, parentColor, 0.55f);
        using (var pen = new Pen(border, 1.2f)) g.DrawPath(pen, boxPath);

        if (Checked)
        {
            using var tickPen = new Pen(Color.White, 2.1f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };
            var left = boxRect.X + 3.6f;
            var middle = boxRect.Y + boxRect.Height / 2f;
            g.DrawLines(tickPen, new[]
            {
                new PointF(left, middle + 0.4f),
                new PointF(left + 3.1f, middle + 3.5f),
                new PointF(left + 7.2f, middle - 3.0f),
            });
        }

        var textColor = !Enabled ? Theme.Muted : Checked || _hover ? Theme.Text : Color.FromArgb(206, 214, 228);
        var textRect = new Rectangle(BoxSize + 8, 0, Math.Max(0, Width - BoxSize - 8), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues)
        {
            using var focusPen = new Pen(Color.FromArgb(160, Theme.Accent), 1f) { DashStyle = DashStyle.Dot };
            g.DrawRectangle(focusPen, 0, 0, Width - 1, Height - 1);
        }
    }
}

/// <summary>ListView nền tối, tự vẽ tiêu đề cột và các dòng để đồng bộ giao diện.</summary>
internal sealed class DarkListView : ListView
{
    public DarkListView()
    {
        OwnerDraw = true;
        View = View.Details;
        FullRowSelect = true;
        HideSelection = false;
        MultiSelect = false;
        HeaderStyle = ColumnHeaderStyle.Nonclickable;
        BorderStyle = BorderStyle.FixedSingle;
        BackColor = Theme.Input;
        ForeColor = Theme.Text;
        Font = Theme.Base;
        UseCompatibleStateImageBehavior = false;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        DoubleBuffered = true;
    }

    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
    {
        using (var back = new SolidBrush(Theme.Card))
            e.Graphics.FillRectangle(back, e.Bounds);

        var rect = new Rectangle(e.Bounds.X + 9, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 14), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? "", Theme.SmallBold, rect, Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using var pen = new Pen(Theme.BorderSoft);
        e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right - 1, e.Bounds.Bottom - 1);
    }

    protected override void OnDrawItem(DrawListViewItemEventArgs e)
    {
        // Ở chế độ Details, từng ô được vẽ trong OnDrawSubItem; chỉ xử lý các chế độ khác
        if (View == View.Details) return;
        var selected = e.Item?.Selected == true;
        using var back = new SolidBrush(selected ? Theme.AccentSoft : Theme.Input);
        e.Graphics.FillRectangle(back, e.Bounds);
        if (e.Item is null) return;
        var rect = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 10), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, e.Item.Text, Font, rect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
        var selected = e.Item?.Selected == true;
        using (var back = new SolidBrush(selected ? Theme.AccentSoft : Theme.Input))
            e.Graphics.FillRectangle(back, e.Bounds);

        var text = e.SubItem?.Text ?? "";
        var itemColor = e.Item?.ForeColor ?? Theme.Text;
        var fore = selected ? Theme.Text : itemColor.IsEmpty ? Theme.Text : itemColor;
        var rect = new Rectangle(e.Bounds.X + 9, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 13), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, text, e.SubItem?.Font ?? Font, rect, fore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using var pen = new Pen(Theme.BorderSoft);
        e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right - 1, e.Bounds.Bottom - 1);
    }
}

/// <summary>Thanh tiến trình mảnh (giá trị 0..1).</summary>
internal sealed class LineBar : Control
{
    private float _value;

    public float Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(value, 0f, 1f);
            Invalidate();
        }
    }

    public LineBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 6;
        BackColor = Theme.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Card);
        if (Width <= 2 || Height <= 0) return;
        using (var track = Shape.RoundRect(new RectangleF(0, 0, Width, Height), Height / 2f))
        using (var trackBrush = new SolidBrush(Theme.BorderSoft))
            g.FillPath(trackBrush, track);

        var fillWidth = Math.Max(0f, Width * _value);
        if (fillWidth < 1f) return;
        using var fill = Shape.RoundRect(new RectangleF(0, 0, fillWidth, Height), Height / 2f);
        using var fillBrush = new SolidBrush(Theme.Accent);
        g.FillPath(fillBrush, fill);
    }
}

/// <summary>Thanh trạng thái bận dạng vệt chạy qua lại.</summary>
internal sealed class BusyBar : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private float _pos;
    private bool _running;

    public bool Running
    {
        get => _running;
        set
        {
            if (_running == value) return;
            _running = value;
            if (value)
            {
                _pos = -0.35f;
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
            Invalidate();
        }
    }

    public BusyBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 4;
        Width = 90;
        BackColor = Theme.Card;
        _timer.Tick += (_, _) =>
        {
            _pos += 0.022f;
            if (_pos > 1f) _pos = -0.35f;
            Invalidate();
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Theme.Card);
        if (Height <= 0 || Width <= 0) return;

        using (var trackPath = Shape.RoundRect(new RectangleF(0, 0, Width, Height), Height / 2f))
        using (var trackBrush = new SolidBrush(Theme.BorderSoft))
            g.FillPath(trackBrush, trackPath);

        if (!_running) return;
        var segmentWidth = Width * 0.32f;
        var x = _pos * Width;
        var left = Math.Max(0f, x);
        var right = Math.Min((float)Width, x + segmentWidth);
        if (right - left < 1f) return;
        using var segment = Shape.RoundRect(new RectangleF(left, 0, right - left, Height), Height / 2f);
        using var brush = new SolidBrush(Theme.Accent);
        g.FillPath(brush, segment);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Trạng thái rỗng: tiêu đề + hướng dẫn + nút (nếu có), căn giữa.</summary>
internal sealed class EmptyState : Panel
{
    private readonly Label _title;
    private readonly Label _hint;
    private readonly RoundedButton? _button;

    public EmptyState(string title, string hint, string? buttonText = null, Action? onClick = null)
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Bg;

        _title = new Label
        {
            Text = title,
            Font = Theme.Hero,
            ForeColor = Theme.Text,
            BackColor = Color.Transparent,
            AutoSize = true,
            MaximumSize = new Size(620, 0),
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false,
        };
        _hint = new Label
        {
            Text = hint,
            Font = Theme.Base,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            AutoSize = true,
            MaximumSize = new Size(620, 0),
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false,
        };
        Controls.Add(_title);
        Controls.Add(_hint);

        if (buttonText is not null)
        {
            _button = Ui.Button(buttonText, ButtonStyle.Primary, 140);
            _button.Click += (_, _) => onClick?.Invoke();
            Controls.Add(_button);
        }
    }

    public void SetText(string title, string hint)
    {
        if (_title.Text == title && _hint.Text == hint) return;
        _title.Text = title;
        _hint.Text = hint;
        PerformLayout();
        Invalidate();
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        var maxWidth = Math.Max(240, Math.Min(620, ClientSize.Width - 48));
        _title.MaximumSize = new Size(maxWidth, 0);
        _hint.MaximumSize = new Size(maxWidth, 0);

        var titleSize = _title.PreferredSize;
        var hintSize = _hint.PreferredSize;
        var gap1 = 12;
        var gap2 = 22;
        var buttonHeight = _button is null ? 0 : _button.Height + gap2;
        var total = titleSize.Height + gap1 + hintSize.Height + buttonHeight;
        var y = Math.Max(24, (ClientSize.Height - total) / 2 - 30);

        _title.Location = new Point(Math.Max(0, (ClientSize.Width - titleSize.Width) / 2), y);
        y += titleSize.Height + gap1;
        _hint.Location = new Point(Math.Max(0, (ClientSize.Width - hintSize.Width) / 2), y);
        y += hintSize.Height + gap2;
        if (_button is not null)
        {
            _button.Location = new Point(Math.Max(0, (ClientSize.Width - _button.Width) / 2), y);
        }
    }
}

internal sealed class DarkColorTable : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground => Theme.Card;
    public override Color ImageMarginGradientBegin => Theme.Card;
    public override Color ImageMarginGradientMiddle => Theme.Card;
    public override Color ImageMarginGradientEnd => Theme.Card;
    public override Color MenuBorder => Theme.Border;
    public override Color MenuItemBorder => Theme.Border;
    public override Color MenuItemSelected => Color.FromArgb(35, 46, 66);
    public override Color MenuItemSelectedGradientBegin => Color.FromArgb(35, 46, 66);
    public override Color MenuItemSelectedGradientEnd => Color.FromArgb(35, 46, 66);
    public override Color MenuItemPressedGradientBegin => Color.FromArgb(35, 46, 66);
    public override Color MenuItemPressedGradientEnd => Color.FromArgb(35, 46, 66);
    public override Color SeparatorDark => Theme.Border;
    public override Color SeparatorLight => Theme.Border;
}

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable())
    {
        RoundedEdges = false;
    }
}
