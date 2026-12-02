namespace TaskPlanner;

/// <summary>Summary report: totals, a stacked bar chart and a per-category table.</summary>
public class ReportForm : Form
{
    public ReportForm()
    {
        Text = "Summary Report";
        Icon = Theme.AppIcon;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1020, 700);
        MinimumSize = new Size(900, 620);
        BackColor = Theme.Background;
        Font = Theme.F(10f);

        var scope = Session.IsAdmin ? "All users" : $"User: {Session.Current!.Username}";
        var header = new HeaderBand
        {
            Title = "Summary Report",
            Subtitle = $"{scope}   |   Generated {DateTime.Now:yyyy-MM-dd HH:mm}"
        };

        var body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(26, 22, 26, 10) };

        var stats = new TableLayoutPanel { Dock = DockStyle.Top, Height = 112, ColumnCount = 4, RowCount = 1, BackColor = Theme.Background };
        for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        stats.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var chart = new BarChart { Dock = DockStyle.Fill };
        var grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 42;

        var chartCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 14, 0), Padding = new Padding(18, 54, 18, 14) };
        chartCard.Controls.Add(chart);
        chartCard.Controls.Add(new Label
        {
            Text = "Tasks by category",
            Font = Theme.F(12f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 16),
            BackColor = Color.White
        });
        // keep the title above the docked chart
        chartCard.Controls.SetChildIndex(chart, 1);

        var tableCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(10, 54, 10, 10) };
        tableCard.Controls.Add(grid);
        tableCard.Controls.Add(new Label
        {
            Text = "Breakdown",
            Font = Theme.F(12f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 16),
            BackColor = Color.White
        });
        tableCard.Controls.SetChildIndex(grid, 1);

        var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Background };
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        lower.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lower.Controls.Add(chartCard, 0, 0);
        lower.Controls.Add(tableCard, 1, 0);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Theme.Background, Padding = new Padding(26, 10, 26, 10) };
        var btnClose = new RoundedButton("Close", ButtonKind.Primary) { Width = 120, Dock = DockStyle.Right, DialogResult = DialogResult.OK };
        footer.Controls.Add(btnClose);

        body.Controls.Add(lower);
        body.Controls.Add(stats);   // docked Top, added after Fill
        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);

        try
        {
            var t = TaskRepository.Totals();
            var rate = t.Total == 0 ? 0 : t.Completed * 100.0 / t.Total;

            var cards = new[]
            {
                new StatCard { Title = "Total tasks", Value = t.Total.ToString(), IconName = "tasks", Accent = Theme.Primary },
                new StatCard { Title = $"Completed ({rate:F0}%)", Value = t.Completed.ToString(), IconName = "check", Accent = Theme.Success },
                new StatCard { Title = "In progress / pending", Value = $"{t.InProgress} / {t.Pending}", IconName = "calendar", Accent = Theme.Info },
                new StatCard { Title = "Overdue", Value = t.Overdue.ToString(), IconName = "close", Accent = Theme.Danger }
            };
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Dock = DockStyle.Fill;
                cards[i].Margin = new Padding(0, 0, i < 3 ? 16 : 0, 16);
                stats.Controls.Add(cards[i], i, 0);
            }

            var summary = TaskRepository.SummaryByCategory();
            chart.SetData(summary);
            grid.DataSource = summary;
            foreach (DataGridViewColumn c in grid.Columns) c.HeaderText = c.Name.ToUpperInvariant();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not generate the report.\n\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
