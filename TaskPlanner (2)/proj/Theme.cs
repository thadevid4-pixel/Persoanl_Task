using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Reflection;

namespace TaskPlanner;

/// <summary>Colors, fonts, embedded images and DataGridView styling used by every screen.</summary>
public static class Theme
{
    // ---- palette (change Primary to re-theme the whole app) ----
    public static readonly Color Primary = ColorTranslator.FromHtml("#4F46E5");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#4338CA");
    public static readonly Color Violet = ColorTranslator.FromHtml("#7C3AED");
    public static readonly Color Background = ColorTranslator.FromHtml("#F1F5F9");
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#1E293B");
    public static readonly Color Text = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color Muted = ColorTranslator.FromHtml("#64748B");
    public static readonly Color Border = ColorTranslator.FromHtml("#E2E8F0");
    public static readonly Color Success = ColorTranslator.FromHtml("#16A34A");
    public static readonly Color Info = ColorTranslator.FromHtml("#0EA5E9");
    public static readonly Color Warning = ColorTranslator.FromHtml("#D97706");
    public static readonly Color Danger = ColorTranslator.FromHtml("#EF4444");

    public static Font F(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", size, style, GraphicsUnit.Point);

    // ---- embedded images ----
    private static readonly Dictionary<string, Image> iconCache = new();
    private static System.Drawing.Icon? appIcon;

    public static System.Drawing.Icon AppIcon
    {
        get
        {
            if (appIcon != null) return appIcon;
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TaskPlanner.Assets.app.ico");
            appIcon = s != null ? new System.Drawing.Icon(s) : SystemIcons.Application;
            return appIcon;
        }
    }

    /// <summary>Loads an embedded PNG from the Assets folder (cached).</summary>
    public static Image Icon(string name)
    {
        if (iconCache.TryGetValue(name, out var cached)) return cached;
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"TaskPlanner.Assets.{name}.png");
        Image result;
        if (s == null) result = new Bitmap(1, 1);
        else
        {
            using var tmp = Image.FromStream(s);
            result = new Bitmap(tmp); // detach from the stream
        }
        iconCache[name] = result;
        return result;
    }

    /// <summary>The white icon recolored to any color (icons are shipped as white shapes).</summary>
    public static Image Tinted(string name, Color color)
    {
        var key = name + "|" + color.ToArgb();
        if (iconCache.TryGetValue(key, out var cached)) return cached;

        var src = Icon(name);
        var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        var matrix = new ColorMatrix(new[]
        {
            new float[] { 0, 0, 0, 0, 0 },
            new float[] { 0, 0, 0, 0, 0 },
            new float[] { 0, 0, 0, 0, 0 },
            new float[] { 0, 0, 0, 1, 0 },
            new[] { color.R / 255f, color.G / 255f, color.B / 255f, 0f, 1f }
        });
        using (var attrs = new ImageAttributes())
        using (var g = Graphics.FromImage(bmp))
        {
            attrs.SetColorMatrix(matrix);
            g.DrawImage(src, new Rectangle(0, 0, bmp.Width, bmp.Height), 0, 0, src.Width, src.Height,
                GraphicsUnit.Pixel, attrs);
        }
        iconCache[key] = bmp;
        return bmp;
    }

    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // ---- controls ----
    public static void StyleCombo(ComboBox c, int width)
    {
        c.Width = width;
        c.Font = F(10.5f);
        c.FlatStyle = FlatStyle.Flat;
        c.BackColor = Color.White;
        c.ForeColor = Text;
    }

    public static void StyleGrid(DataGridView g)
    {
        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(g, true);

        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Color.White;
        g.GridColor = ColorTranslator.FromHtml("#EEF2F7");
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 44;
        g.RowHeadersVisible = false;
        g.RowTemplate.Height = 48;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.ReadOnly = true;
        g.MultiSelect = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        var header = g.ColumnHeadersDefaultCellStyle;
        header.BackColor = ColorTranslator.FromHtml("#F8FAFC");
        header.ForeColor = Muted;
        header.Font = F(8.5f, FontStyle.Bold);
        header.Padding = new Padding(10, 0, 0, 0);
        header.SelectionBackColor = header.BackColor;
        header.SelectionForeColor = header.ForeColor;

        var cell = g.DefaultCellStyle;
        cell.BackColor = Color.White;
        cell.ForeColor = Text;
        cell.Font = F(10f);
        cell.Padding = new Padding(10, 0, 0, 0);
        cell.SelectionBackColor = ColorTranslator.FromHtml("#EEF2FF");
        cell.SelectionForeColor = Text;

        g.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn col in g.Columns) col.HeaderText = col.Name.ToUpperInvariant();
        };
    }

    /// <summary>Colored priority/status badges and red overdue deadlines in the task grid.</summary>
    public static void AttachTaskGridPainting(DataGridView g)
    {
        g.DataBindingComplete += (_, _) =>
        {
            if (g.Columns.Contains("Title")) g.Columns["Title"]!.FillWeight = 230;
        };

        g.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex].Name != "Deadline") return;
            var status = g.Rows[e.RowIndex].Cells["Status"].Value?.ToString();
            if (status != "Completed" &&
                DateTime.TryParseExact(e.Value?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var due) &&
                due.Date < DateTime.Today)
            {
                e.CellStyle!.ForeColor = Danger;
                e.CellStyle.Font = F(10f, FontStyle.Bold);
            }
        };

        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var name = g.Columns[e.ColumnIndex].Name;
            var text = e.Value?.ToString() ?? "";
            if (name == "Priority")
            {
                var color = text == "High" ? Danger : text == "Medium" ? Warning : Success;
                PaintBadge(e, text, color);
            }
            else if (name == "Status")
            {
                var color = text == "Completed" ? Success : text == "In Progress" ? Info : Muted;
                PaintBadge(e, text, color);
            }
        };
    }

    public static void PaintBadge(DataGridViewCellPaintingEventArgs e, string text, Color color)
    {
        e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground |
                              DataGridViewPaintParts.Border);
        using var f = F(8.5f, FontStyle.Bold);
        var size = TextRenderer.MeasureText(e.Graphics!, text, f, new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding);
        var r = new Rectangle(e.CellBounds.X + 10, e.CellBounds.Y + (e.CellBounds.Height - 26) / 2, size.Width + 24, 26);
        e.Graphics!.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundRect(r, 13))
        using (var br = new SolidBrush(Color.FromArgb(30, color)))
            e.Graphics.FillPath(br, path);
        TextRenderer.DrawText(e.Graphics, text, f, r, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        e.Handled = true;
    }
}
