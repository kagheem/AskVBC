using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace AskVBC;

// Helpers for drawing and for color animation
internal static class Ui
{
    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Mixes two colors: t = 0 gives a, t = 1 gives b
    public static Color Lerp(Color a, Color b, float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

// A chat message bubble with round corners and a fade-in value
public class BubbleLabel : Label
{
    private const TextFormatFlags Flags =
        TextFormatFlags.Left | TextFormatFlags.Top |
        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color BubbleColor { get; set; } = Color.LightGray;

    // 0 = invisible (same as the background), 1 = fully visible
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Progress { get; set; } = 1f;

    public BubbleLabel()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
        AutoSize = false;
        UseMnemonic = false;
    }

    // Measures how big the bubble must be for the text
    public override Size GetPreferredSize(Size proposedSize)
    {
        int maxWidth = proposedSize.Width > 0 ? proposedSize.Width : 100000;
        Size text = TextRenderer.MeasureText(Text, Font,
            new Size(maxWidth - Padding.Horizontal, 0), Flags);
        return new Size(text.Width + Padding.Horizontal + 2, text.Height + Padding.Vertical);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color background = Parent?.BackColor ?? Color.White;
        Color fill = Ui.Lerp(background, BubbleColor, Progress);
        Color textColor = Ui.Lerp(background, ForeColor, Progress);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Ui.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 16))
        using (var brush = new SolidBrush(fill))
        {
            e.Graphics.FillPath(brush, path);
        }

        var textRect = new Rectangle(Padding.Left, Padding.Top,
            Width - Padding.Horizontal, Height - Padding.Vertical);
        TextRenderer.DrawText(e.Graphics, Text, Font, textRect, textColor, Flags);
    }
}

// A button with round corners and a smooth hover fade
public class RoundButton : Button
{
    private float _mix;      // 0 = normal color, 1 = hover color
    private float _target;   // where the fade is going
    private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 15 };

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color HoverColor { get; set; } = Color.Gray;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Radius { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool LeftAligned { get; set; }

    public RoundButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        _timer.Tick += (s, e) =>
        {
            const float step = 0.18f;
            if (_mix < _target) _mix = Math.Min(_target, _mix + step);
            else _mix = Math.Max(_target, _mix - step);

            Invalidate();
            if (_mix == _target) _timer.Stop();
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _target = 1f;
        _timer.Start();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _target = 0f;
        _timer.Start();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color fill = Ui.Lerp(BackColor, HoverColor, _mix);
        using (var path = Ui.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
        using (var brush = new SolidBrush(fill))
        {
            g.FillPath(brush, path);
        }

        TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.NoPrefix
            | (LeftAligned ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
        int left = LeftAligned ? 16 : 0;
        var rect = new Rectangle(left, 0, Width - left, Height);
        TextRenderer.DrawText(g, Text, Font, rect, ForeColor, flags);
    }
}

// A panel with round corners and a thin border (used for the input bar)
public class RoundPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color FillColor { get; set; } = Color.White;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color BorderColor { get; set; } = Color.Silver;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Radius { get; set; } = 20;

    public RoundPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var path = Ui.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
        using (var brush = new SolidBrush(FillColor))
        using (var pen = new Pen(BorderColor, 1.5f))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
    }
}