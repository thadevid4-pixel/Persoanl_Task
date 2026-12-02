using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TaskPlanner;

public enum ButtonKind { Primary, Secondary, Success, DangerSoft }

/// <summary>Flat button with rounded corners, hover effect and an optional icon.</summary>
public class RoundedButton : Button
{
    private readonly ButtonKind kind;
    private readonly string? iconName;
    private bool hover, pressed;

    public RoundedButton(string text, ButtonKind kind, string? icon = null)
    {
        this.kind = kind;
        iconName = icon;
        Text = text;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Theme.F(10f, FontStyle.Bold);
        using var f = Theme.F(10f, FontStyle.Bold);
        var w = TextRenderer.MeasureText(text, f).Width + (icon != null ? 70 : 44);
        Size = new Size(Math.Max(w, 100), 44);
    }

    private (Color bg, Color fg, Color? border) Palette()
    {
        if (!Enabled) return (Color.FromArgb(226, 232, 240), Color.FromArgb(148, 163, 184), null);
        return kind switch
        {
            ButtonKind.Primary => (pressed ? Color.FromArgb(55, 48, 163) : hover ? Theme.PrimaryDark : Theme.Primary, Color.White, null),
            ButtonKind.Success => (pressed ? Color.FromArgb(21, 128, 61) : hover ? Color.FromArgb(22, 140, 66) : Theme.Success, Color.White, null),
            ButtonKind.DangerSoft => (hover ? Color.FromArgb(254, 202, 202) : Color.FromArgb(254, 226, 226), Color.FromArgb(220, 38, 38), null),
            _ => (hover ? Color.FromArgb(241, 245, 249) : Color.White, Theme.Text, (Color?)Theme.Border)
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        var (bg, fg, border) = Palette();
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.RoundRect(rect, 10))
        using (var br = new SolidBrush(bg))
        {
            g.FillPath(br, path);
            if (border != null)
            {
                using var pen = new Pen(border.Value);
                g.DrawPath(pen, path);
            }
        }

        var textSize = TextRenderer.MeasureText(g, Text, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        int iconW = iconName != null ? 18 : 0;
        int gap = iconName != null ? 8 : 0;
        int x = (Width - (iconW + gap + textSize.Width)) / 2;
        if (iconName != null)
            g.DrawImage(Theme.Tinted(iconName, fg), new Rectangle(x, (Height - 18) / 2, 18, 18));
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + iconW + gap, 0, textSize.Width + 4, Height), fg,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
}

/// <summary>Rounded text box with a left icon, placeholder text and a highlighted border on focus.</summary>
public class InputBox : UserControl
{
    private readonly TextBox tb = new();
    private readonly Label placeholder = new();
    private readonly string? iconName;
    private readonly bool multiline;
    private bool focused;

    public InputBox(string? icon, bool password, string placeholderText, bool multiline = false)
    {
        iconName = icon;
        this.multiline = multiline;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        Size = new Size(260, multiline ? 92 : 42);

        tb.BorderStyle = BorderStyle.None;
        tb.Font = Theme.F(10.5f);
        tb.BackColor = Color.White;
        tb.ForeColor = Theme.Text;
        tb.UseSystemPasswordChar = password;
        if (multiline)
        {
            tb.Multiline = true;
            tb.AcceptsReturn = true;
            tb.WordWrap = true;
            tb.ScrollBars = ScrollBars.Vertical;
        }

        placeholder.Text = placeholderText;
        placeholder.Font = tb.Font;
        placeholder.ForeColor = Color.FromArgb(148, 163, 184);
        placeholder.BackColor = Color.White;
        placeholder.AutoSize = true;
        placeholder.Cursor = Cursors.IBeam;
        placeholder.Click += (_, _) => tb.Focus();

        tb.TextChanged += (_, _) =>
        {
            placeholder.Visible = tb.Text.Length == 0;
            OnTextChanged(EventArgs.Empty);
        };
        tb.Enter += (_, _) => { focused = true; Invalidate(); };
        tb.Leave += (_, _) => { focused = false; Invalidate(); };

        Controls.Add(tb);
        Controls.Add(placeholder);
        placeholder.BringToFront();
        LayoutInner();
    }

    [AllowNull]
    public override string Text
    {
        get => tb.Text;
        set => tb.Text = value ?? "";
    }

    public int MaxLength
    {
        get => tb.MaxLength;
        set => tb.MaxLength = value;
    }

    public void FocusInput() => tb.Focus();

    private void LayoutInner()
    {
        int left = iconName != null ? 44 : 14;
        tb.Left = left;
        tb.Width = Math.Max(20, Width - left - 14);
        if (multiline)
        {
            tb.Top = 10;
            tb.Height = Math.Max(20, Height - 20);
            placeholder.Location = new Point(left + 2, 10);
        }
        else
        {
            tb.Top = (Height - tb.Height) / 2;
            placeholder.Location = new Point(left + 2, (Height - placeholder.Height) / 2);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutInner();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutInner();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var path = Theme.RoundRect(rect, 10))
        {
            using (var br = new SolidBrush(Color.White)) g.FillPath(br, path);
            using var pen = new Pen(focused ? Theme.Primary : Theme.Border, focused ? 2f : 1f);
            g.DrawPath(pen, path);
        }
        if (iconName != null && !multiline)
            g.DrawImage(Theme.Tinted(iconName, focused ? Theme.Primary : Color.FromArgb(148, 163, 184)),
                new Rectangle(14, (Height - 20) / 2, 20, 20));
    }
}

/// <summary>White rounded panel with a thin border; used for every "card" on screen.</summary>
public class CardPanel : Panel
{
    public CardPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 14);
        using (var br = new SolidBrush(Color.White)) g.FillPath(br, path);
        using var pen = new Pen(Theme.Border);
        g.DrawPath(pen, path);
    }
}

/// <summary>Dashboard card: colored icon, big number and a caption.</summary>
public class StatCard : Control
{
    private string title = "", value = "0", iconName = "tasks";
    private Color accent = Theme.Primary;

    public StatCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(220, 94);
    }

    public string Title { get => title; set { title = value; Invalidate(); } }
    public string Value { get => value; set { this.value = value; Invalidate(); } }
    public string IconName { get => iconName; set { iconName = value; Invalidate(); } }
    public Color Accent { get => accent; set { accent = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        using (var path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 14))
        {
            using (var br = new SolidBrush(Color.White)) g.FillPath(br, path);
            using var pen = new Pen(Theme.Border);
            g.DrawPath(pen, path);
        }

        int cy = Height / 2;
        var circle = new Rectangle(20, cy - 24, 48, 48);
        using (var br = new SolidBrush(Color.FromArgb(30, accent))) g.FillEllipse(br, circle);
        g.DrawImage(Theme.Tinted(iconName, accent), new Rectangle(circle.X + 12, circle.Y + 12, 24, 24));

        using var fv = Theme.F(21f, FontStyle.Bold);
        using var ft = Theme.F(9.5f);
        TextRenderer.DrawText(g, value, fv, new Point(84, cy - 32), Theme.Text, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, title, ft, new Point(86, cy + 8), Theme.Muted, TextFormatFlags.NoPadding);
    }
}

/// <summary>Stacked bar chart (completed vs open) per category, drawn with GDI+.</summary>
public class BarChart : Control
{
    private DataTable? data;

    public BarChart()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    public void SetData(DataTable table)
    {
        data = table;
        Invalidate();
    }

    private static int Num(DataRow r, string col) =>
        r.Table.Columns.Contains(col) && !r.IsNull(col) ? Convert.ToInt32(r[col]) : 0;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using var small = Theme.F(8.5f);

        if (data == null || data.Rows.Count == 0)
        {
            TextRenderer.DrawText(g, "No data to chart yet", small, ClientRectangle, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        // legend (top right)
        int lx = Width - 170;
        foreach (var (label, color) in new[] { ("Completed", Theme.Success), ("Open", Theme.Primary) })
        {
            using var br = new SolidBrush(color);
            g.FillEllipse(br, lx, 6, 10, 10);
            TextRenderer.DrawText(g, label, small, new Point(lx + 14, 3), Theme.Muted, TextFormatFlags.NoPadding);
            lx += 84;
        }

        const int left = 34, bottom = 40, top = 30, right = 8;
        var plot = new Rectangle(left, top, Math.Max(10, Width - left - right), Math.Max(10, Height - top - bottom));

        int max = 1;
        foreach (DataRow r in data.Rows) max = Math.Max(max, Num(r, "Completed") + Num(r, "Open"));
        int step = max <= 5 ? 1 : (int)Math.Ceiling(max / 5.0);
        int axisMax = (int)Math.Ceiling(max / (double)step) * step;

        using var gridPen = new Pen(Color.FromArgb(238, 242, 247));
        for (int v = 0; v <= axisMax; v += step)
        {
            int y = plot.Bottom - (int)(plot.Height * (v / (double)axisMax));
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            TextRenderer.DrawText(g, v.ToString(), small, new Rectangle(0, y - 8, left - 6, 16), Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        int n = data.Rows.Count;
        float slot = plot.Width / (float)n;
        int barW = (int)Math.Min(56, slot * 0.5f);
        for (int i = 0; i < n; i++)
        {
            var row = data.Rows[i];
            int done = Num(row, "Completed"), open = Num(row, "Open");
            int x = plot.Left + (int)(slot * i + (slot - barW) / 2f);
            int hDone = (int)(plot.Height * (done / (double)axisMax));
            int hOpen = (int)(plot.Height * (open / (double)axisMax));

            if (hDone > 0)
            {
                using var br = new SolidBrush(Theme.Success);
                g.FillRectangle(br, x, plot.Bottom - hDone, barW, hDone);
            }
            if (hOpen > 0)
            {
                using var br = new SolidBrush(Theme.Primary);
                g.FillRectangle(br, x, plot.Bottom - hDone - hOpen, barW, hOpen);
            }
            var labelRect = new Rectangle((int)(plot.Left + slot * i), plot.Bottom + 6, (int)slot, 32);
            TextRenderer.DrawText(g, row["Category"]?.ToString() ?? "", small, labelRect, Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>Dark navigation button with icon; highlights when active or hovered.</summary>
public class SidebarButton : Control
{
    private readonly string iconName;
    private bool hover, active;

    public SidebarButton(string text, string icon)
    {
        Text = text;
        iconName = icon;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(200, 46);
        Cursor = Cursors.Hand;
        Font = Theme.F(10.5f);
    }

    public bool Active { get => active; set { active = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Sidebar);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        if (active || hover)
        {
            using var path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 10);
            using var br = new SolidBrush(active ? Theme.Primary : Theme.SidebarHover);
            g.FillPath(br, path);
        }
        var fg = active || hover ? Color.White : Color.FromArgb(148, 163, 184);
        g.DrawImage(Theme.Tinted(iconName, fg), new Rectangle(16, (Height - 18) / 2, 18, 18));
        TextRenderer.DrawText(g, Text, Font, new Rectangle(46, 0, Width - 50, Height),
            active || hover ? Color.White : Color.FromArgb(203, 213, 225),
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
}

/// <summary>Round user avatar showing the first letter of the username.</summary>
public class Avatar : Control
{
    private string letter = "?";

    public Avatar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(40, 40);
    }

    public string Letter { get => letter; set { letter = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Sidebar);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var br = new LinearGradientBrush(r, Theme.Primary, Theme.Violet, 45f))
            g.FillEllipse(br, r);
        using var f = Theme.F(12f, FontStyle.Bold);
        TextRenderer.DrawText(g, letter, f, r, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Gradient banner at the top of dialogs with a title and subtitle.</summary>
public class HeaderBand : Control
{
    private string title = "", subtitle = "";

    public HeaderBand()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        Height = 92;
    }

    public string Title { get => title; set { title = value; Invalidate(); } }
    public string Subtitle { get => subtitle; set { subtitle = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = ClientRectangle;
        if (r.Width <= 0 || r.Height <= 0) return;
        using (var br = new LinearGradientBrush(r, Theme.PrimaryDark, Theme.Violet, 0f))
            g.FillRectangle(br, r);
        // soft decorative circles
        using (var br = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
        {
            g.FillEllipse(br, r.Right - 150, -60, 190, 190);
            g.FillEllipse(br, r.Right - 260, 40, 110, 110);
        }
        using var ft = Theme.F(16f, FontStyle.Bold);
        using var fs = Theme.F(9.5f);
        TextRenderer.DrawText(g, title, ft, new Point(30, 17), Color.White, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, subtitle, fs, new Point(31, 52), Color.FromArgb(224, 231, 255), TextFormatFlags.NoPadding);
    }
}
