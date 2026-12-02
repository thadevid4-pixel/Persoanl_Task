using System.Data;
using System.Text;

namespace TaskPlanner;

public class MainForm : Form
{
    public bool LoggedOut { get; private set; }

    private readonly DataGridView grid = new();
    private readonly InputBox txtSearch = new("search", false, "Search tasks...");
    private readonly ComboBox cmbCategory = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox cmbPriority = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox chkOverdue = new() { Text = "Overdue only", AutoSize = true, Font = Theme.F(10f), ForeColor = Theme.Muted, BackColor = Color.White };
    private readonly Label lblDate = new();
    private readonly Label lblEmpty = new();
    private readonly StatCard cardTotal = new() { Title = "Total tasks", IconName = "tasks", Accent = Theme.Primary };
    private readonly StatCard cardDone = new() { Title = "Completed", IconName = "check", Accent = Theme.Success };
    private readonly StatCard cardProgress = new() { Title = "In progress", IconName = "calendar", Accent = Theme.Info };
    private readonly StatCard cardOverdue = new() { Title = "Overdue", IconName = "close", Accent = Theme.Danger };
    private bool loading;

    public MainForm()
    {
        var user = Session.Current!;
        Text = "Task Planner";
        Icon = Theme.AppIcon;
        BackColor = Theme.Background;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1320, 800);
        MinimumSize = new Size(1120, 680);
        Font = Theme.F(10f);

        // =============== SIDEBAR ===============
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = Theme.Sidebar, Padding = new Padding(25, 0, 25, 0) };

        var brand = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Theme.Sidebar };
        brand.Controls.Add(new PictureBox { Image = Theme.Icon("logo"), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(40, 40), Location = new Point(0, 28), BackColor = Theme.Sidebar });
        brand.Controls.Add(new Label { Text = "Task Planner", ForeColor = Color.White, Font = Theme.F(14f, FontStyle.Bold), AutoSize = true, Location = new Point(50, 34), BackColor = Theme.Sidebar });

        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Sidebar, Padding = new Padding(0, 8, 0, 0) };
        var btnTasks = new SidebarButton(Session.IsAdmin ? "All Tasks" : "My Tasks", "tasks") { Active = true, Margin = new Padding(0, 0, 0, 6) };
        var btnReport = new SidebarButton("Summary Report", "chart") { Margin = new Padding(0, 0, 0, 6) };
        var btnExport = new SidebarButton("Export CSV", "download") { Margin = new Padding(0, 0, 0, 6) };
        btnReport.Click += (_, _) => { using var f = new ReportForm(); f.ShowDialog(this); };
        btnExport.Click += (_, _) => ExportCsv();
        nav.Controls.AddRange(new Control[] { btnTasks, btnReport, btnExport });
        if (Session.IsAdmin)
        {
            var btnUsers = new SidebarButton("Manage Users", "users") { Margin = new Padding(0, 0, 0, 6) };
            btnUsers.Click += (_, _) => { using var f = new UsersForm(); f.ShowDialog(this); LoadData(); };
            nav.Controls.Add(btnUsers);
        }

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 140, BackColor = Theme.Sidebar };
        bottom.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.SidebarHover });
        bottom.Controls.Add(new Avatar { Letter = char.ToUpper(user.Username[0]).ToString(), Location = new Point(0, 22) });
        bottom.Controls.Add(new Label { Text = user.Username, ForeColor = Color.White, Font = Theme.F(10.5f, FontStyle.Bold), AutoSize = true, Location = new Point(52, 22), BackColor = Theme.Sidebar });
        bottom.Controls.Add(new Label { Text = user.Role, ForeColor = ColorTranslator.FromHtml("#94A3B8"), Font = Theme.F(9f), AutoSize = true, Location = new Point(53, 44), BackColor = Theme.Sidebar });
        var btnLogout = new SidebarButton("Logout", "logout") { Location = new Point(0, 82) };
        btnLogout.Click += (_, _) => Logout();
        bottom.Controls.Add(btnLogout);

        sidebar.Controls.Add(nav);
        sidebar.Controls.Add(bottom);
        sidebar.Controls.Add(brand);

        // =============== CONTENT ===============
        var content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(30, 26, 30, 26) };

        // header
        var header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Theme.Background };
        var h = DateTime.Now.Hour;
        var greet = h < 12 ? "Good morning" : h < 18 ? "Good afternoon" : "Good evening";
        var lblHello = new Label { Text = $"{greet}, {char.ToUpper(user.Username[0])}{user.Username[1..]}", Font = Theme.F(21f, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Location = new Point(0, 0), BackColor = Theme.Background };
        lblDate.Font = Theme.F(10.5f);
        lblDate.ForeColor = Theme.Muted;
        lblDate.AutoSize = true;
        lblDate.Location = new Point(2, 44);
        lblDate.BackColor = Theme.Background;
        var btnNew = new RoundedButton("New Task", ButtonKind.Primary, "plus") { Top = 8, Height = 44 };
        btnNew.Click += (_, _) => AddTask();
        header.Controls.AddRange(new Control[] { lblHello, lblDate, btnNew });
        header.Resize += (_, _) => btnNew.Left = header.ClientSize.Width - btnNew.Width;

        // stat cards
        var stats = new TableLayoutPanel { Dock = DockStyle.Top, Height = 112, ColumnCount = 4, RowCount = 1, BackColor = Theme.Background };
        for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        stats.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var cards = new[] { cardTotal, cardDone, cardProgress, cardOverdue };
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].Dock = DockStyle.Fill;
            cards[i].Margin = new Padding(0, 0, i < 3 ? 18 : 0, 18);
            stats.Controls.Add(cards[i], i, 0);
        }

        // table card
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 14) };

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, WrapContents = false };
        txtSearch.Width = 290;
        txtSearch.Margin = new Padding(0, 0, 0, 0);
        Theme.StyleCombo(cmbCategory, 150);
        Theme.StyleCombo(cmbPriority, 130);
        Theme.StyleCombo(cmbStatus, 140);
        cmbCategory.Margin = new Padding(14, 7, 0, 0);
        cmbPriority.Margin = new Padding(10, 7, 0, 0);
        cmbStatus.Margin = new Padding(10, 7, 0, 0);
        chkOverdue.Margin = new Padding(16, 10, 0, 0);
        var btnClear = new RoundedButton("Clear", ButtonKind.Secondary) { Height = 36, Margin = new Padding(12, 3, 0, 0) };
        btnClear.Click += (_, _) => ClearFilters();
        toolbar.Controls.AddRange(new Control[] { txtSearch, cmbCategory, cmbPriority, cmbStatus, chkOverdue, btnClear });

        Theme.StyleGrid(grid);
        grid.Dock = DockStyle.Fill;
        Theme.AttachTaskGridPainting(grid);
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditTask(); };

        lblEmpty.Text = "No tasks found. Click \"New Task\" to add one, or clear the filters.";
        lblEmpty.Font = Theme.F(10.5f);
        lblEmpty.ForeColor = Theme.Muted;
        lblEmpty.AutoSize = true;
        lblEmpty.BackColor = Color.White;
        lblEmpty.Location = new Point(24, 70);
        lblEmpty.Visible = false;
        grid.Controls.Add(lblEmpty);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 62, BackColor = Color.White, Padding = new Padding(0, 14, 0, 0) };
        var btnEdit = new RoundedButton("Edit", ButtonKind.Secondary, "edit") { Margin = new Padding(0, 0, 10, 0) };
        var btnDone = new RoundedButton("Mark as done", ButtonKind.Success, "check") { Margin = new Padding(0, 0, 10, 0) };
        var btnDelete = new RoundedButton("Delete", ButtonKind.DangerSoft, "trash");
        btnEdit.Click += (_, _) => EditTask();
        btnDone.Click += (_, _) => MarkCompleted();
        btnDelete.Click += (_, _) => DeleteTask();
        actions.Controls.AddRange(new Control[] { btnEdit, btnDone, btnDelete });

        card.Controls.Add(grid);
        card.Controls.Add(actions);
        card.Controls.Add(toolbar);

        // docking order: Fill first, then the others (last added docks first)
        content.Controls.Add(card);
        content.Controls.Add(stats);
        content.Controls.Add(header);

        Controls.Add(content);
        Controls.Add(sidebar);

        // =============== data / events ===============
        loading = true;
        cmbPriority.Items.Add("All priorities");
        cmbPriority.Items.AddRange(Lists.Priorities);
        cmbStatus.Items.Add("All statuses");
        cmbStatus.Items.AddRange(Lists.Statuses);
        cmbPriority.SelectedIndex = 0;
        cmbStatus.SelectedIndex = 0;
        LoadCategories();
        loading = false;

        txtSearch.TextChanged += (_, _) => LoadData();
        cmbCategory.SelectedIndexChanged += (_, _) => LoadData();
        cmbPriority.SelectedIndexChanged += (_, _) => LoadData();
        cmbStatus.SelectedIndexChanged += (_, _) => LoadData();
        chkOverdue.CheckedChanged += (_, _) => LoadData();

        FormClosing += (_, e) =>
        {
            if (LoggedOut) return;
            if (MessageBox.Show("Exit the application?", "Confirm exit",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
                e.Cancel = true;
        };

        // always start with every task visible
        Shown += (_, _) => ClearFilters();

        LoadData();
    }

    // ---------------- data loading ----------------
    private void LoadCategories()
    {
        var previous = cmbCategory.SelectedItem?.ToString();
        var wasLoading = loading;
        loading = true;
        cmbCategory.Items.Clear();
        cmbCategory.Items.Add("All categories");
        try { cmbCategory.Items.AddRange(TaskRepository.Categories().Cast<object>().ToArray()); }
        catch (Exception ex) { ShowError("Could not load categories", ex); }
        var idx = previous == null ? 0 : cmbCategory.Items.IndexOf(previous);
        cmbCategory.SelectedIndex = idx < 0 ? 0 : idx;
        loading = wasLoading;
    }

    private static string? Selected(ComboBox c) => c.SelectedIndex <= 0 ? null : c.SelectedItem?.ToString();

    private void LoadData()
    {
        if (loading) return;
        try
        {
            var table = TaskRepository.Search(txtSearch.Text.Trim(), Selected(cmbCategory),
                Selected(cmbPriority), Selected(cmbStatus), chkOverdue.Checked);
            grid.DataSource = table;
            if (grid.Columns.Contains("Id")) grid.Columns["Id"]!.Visible = false;
            if (grid.Columns.Contains("Owner")) grid.Columns["Owner"]!.Visible = Session.IsAdmin;
            lblEmpty.Visible = table.Rows.Count == 0;
            UpdateStats();
        }
        catch (Exception ex)
        {
            ShowError("Could not load tasks", ex);
        }
    }

    private void UpdateStats()
    {
        var t = TaskRepository.Totals();
        cardTotal.Value = t.Total.ToString();
        cardDone.Value = t.Completed.ToString();
        cardProgress.Value = t.InProgress.ToString();
        cardOverdue.Value = t.Overdue.ToString();
        var due = TaskRepository.DueToday();
        lblDate.Text = DateTime.Today.ToString("dddd, d MMMM yyyy") +
                       (due > 0 ? $"   |   {due} task{(due == 1 ? "" : "s")} due today" : "   |   Nothing due today");
    }

    private void ClearFilters()
    {
        loading = true;
        txtSearch.Text = "";
        cmbCategory.SelectedIndex = 0;
        cmbPriority.SelectedIndex = 0;
        cmbStatus.SelectedIndex = 0;
        chkOverdue.Checked = false;
        loading = false;
        LoadData();
    }

    private int? SelectedId =>
        grid.CurrentRow == null ? null : Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);

    // ---------------- actions ----------------
    private void AddTask()
    {
        using var f = new TaskEditForm(null);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        LoadCategories();
        LoadData();
        MessageBox.Show("Task added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void EditTask()
    {
        var id = SelectedId;
        if (id == null) { MessageBox.Show("Please select a task first.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using var f = new TaskEditForm(id);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        LoadCategories();
        LoadData();
        MessageBox.Show("Task updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void DeleteTask()
    {
        var id = SelectedId;
        if (id == null) { MessageBox.Show("Please select a task to delete.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        var title = grid.CurrentRow!.Cells["Title"].Value?.ToString();
        if (MessageBox.Show($"Delete the task \"{title}\"?\nThis cannot be undone.", "Confirm delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            TaskRepository.Delete(id.Value);
            LoadCategories();
            LoadData();
            MessageBox.Show("Task deleted.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowError("Could not delete the task", ex); }
    }

    private void MarkCompleted()
    {
        var id = SelectedId;
        if (id == null) { MessageBox.Show("Please select a task first.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show("Mark this task as completed?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { TaskRepository.SetStatus(id.Value, "Completed"); LoadData(); }
        catch (Exception ex) { ShowError("Could not update the task", ex); }
    }

    private void ExportCsv()
    {
        if (grid.DataSource is not DataTable dt || dt.Rows.Count == 0)
        {
            MessageBox.Show("There is no data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dlg = new SaveFileDialog { Filter = "CSV file (*.csv)|*.csv", FileName = $"tasks_{DateTime.Today:yyyyMMdd}.csv" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var cols = dt.Columns.Cast<DataColumn>().Where(c => c.ColumnName != "Id").ToList();
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", cols.Select(c => Csv(c.ColumnName))));
            foreach (DataRow r in dt.Rows)
                sb.AppendLine(string.Join(",", cols.Select(c => Csv(r[c]?.ToString()))));
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); // BOM so Excel opens it correctly
            MessageBox.Show("Exported successfully.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (IOException ex) { ShowError("Could not write the file. Is it open in another program?", ex); }
        catch (UnauthorizedAccessException ex) { ShowError("You do not have permission to save there", ex); }
    }

    private static string Csv(string? s)
    {
        s ??= "";
        return s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    private void Logout()
    {
        if (MessageBox.Show("Log out of your account?", "Confirm logout",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        LoggedOut = true;
        Session.Current = null;
        Close();
    }

    private static void ShowError(string message, Exception ex) =>
        MessageBox.Show($"{message}.\n\nDetails: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
