namespace TaskPlanner;

public class TaskEditForm : Form
{
    private readonly int? taskId;
    private TaskItem? existing;

    private readonly InputBox txtTitle = new("tasks", false, "What needs to be done?") { MaxLength = 100 };
    private readonly InputBox txtDescription = new(null, false, "Optional notes", true) { MaxLength = 500 };
    private readonly ComboBox cmbCategory = new() { DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 30 };
    private readonly ComboBox cmbPriority = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker dtpDeadline = new() { Format = DateTimePickerFormat.Short, Font = Theme.F(10.5f) };
    private readonly ComboBox cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    private readonly Label errTitle = MakeError();
    private readonly Label errCategory = MakeError();
    private readonly Label errDate = MakeError();

    public TaskEditForm(int? taskId)
    {
        this.taskId = taskId;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        Icon = Theme.AppIcon;
        BackColor = Color.White;
        Font = Theme.F(10f);
        Text = taskId == null ? "New Task" : "Edit Task";

        var header = new HeaderBand
        {
            Title = taskId == null ? "New Task" : "Edit Task",
            Subtitle = "Fill in the details below. Fields marked * are required."
        };

        Theme.StyleCombo(cmbCategory, 240);
        Theme.StyleCombo(cmbPriority, 240);
        Theme.StyleCombo(cmbStatus, 240);
        dtpDeadline.Width = 240;
        cmbPriority.Items.AddRange(Lists.Priorities);
        cmbStatus.Items.AddRange(Lists.Statuses);
        cmbPriority.SelectedItem = "Medium";
        cmbStatus.SelectedItem = "Pending";

        var cats = new SortedSet<string>(Lists.DefaultCategories);
        try { foreach (var c in TaskRepository.Categories()) cats.Add(c); } catch { /* defaults are enough */ }
        cmbCategory.Items.AddRange(cats.Cast<object>().ToArray());

        int y = 116;
        Add(Caption("Title *"), 30, y);
        txtTitle.SetBounds(30, y + 22, 500, 42); Controls.Add(txtTitle);
        errTitle.Location = new Point(32, y + 68); Controls.Add(errTitle);
        y += 92;

        Add(Caption("Description"), 30, y);
        txtDescription.SetBounds(30, y + 22, 500, 92); Controls.Add(txtDescription);
        y += 130;

        Add(Caption("Category *"), 30, y);
        Add(Caption("Priority"), 290, y);
        Add(cmbCategory, 30, y + 22);
        Add(cmbPriority, 290, y + 22);
        errCategory.Location = new Point(32, y + 56); Controls.Add(errCategory);
        y += 84;

        Add(Caption("Deadline"), 30, y);
        Add(Caption("Status"), 290, y);
        Add(dtpDeadline, 30, y + 22);
        Add(cmbStatus, 290, y + 22);
        errDate.Location = new Point(32, y + 56); Controls.Add(errDate);
        y += 90;

        var btnCancel = new RoundedButton("Cancel", ButtonKind.Secondary) { Width = 110, Location = new Point(300, y) };
        var btnSave = new RoundedButton("Save task", ButtonKind.Primary, "check") { Width = 130, Location = new Point(420, y) };
        btnCancel.DialogResult = DialogResult.Cancel;
        btnSave.Click += (_, _) => Save();
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(btnCancel);
        Controls.Add(btnSave);

        ClientSize = new Size(560, y + 40 + 24);
        Controls.Add(header);

        if (taskId != null) LoadExisting(taskId.Value);
    }

    private static Label MakeError() => new()
    {
        AutoSize = true,
        ForeColor = Theme.Danger,
        Font = Theme.F(9f),
        BackColor = Color.White,
        Text = ""
    };

    private static Label Caption(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = Theme.Muted,
        Font = Theme.F(9f, FontStyle.Bold),
        BackColor = Color.White
    };

    private void Add(Control c, int x, int y) { c.Location = new Point(x, y); Controls.Add(c); }

    private void LoadExisting(int id)
    {
        try
        {
            existing = TaskRepository.GetById(id);
            if (existing == null)
            {
                MessageBox.Show("This task no longer exists.", "Not found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Shown += (_, _) => Close();
                return;
            }
            txtTitle.Text = existing.Title;
            txtDescription.Text = existing.Description;
            cmbCategory.Text = existing.Category;
            cmbPriority.SelectedItem = existing.Priority;
            dtpDeadline.Value = existing.Deadline;
            cmbStatus.SelectedItem = existing.Status;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not load the task.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Shown += (_, _) => Close();
        }
    }

    private bool ValidateForm()
    {
        errTitle.Text = errCategory.Text = errDate.Text = "";
        bool ok = true;

        var title = txtTitle.Text.Trim();
        if (title.Length == 0) { errTitle.Text = "Title is required."; ok = false; }
        else if (title.Length > 100) { errTitle.Text = "Title must be 100 characters or fewer."; ok = false; }

        if (cmbCategory.Text.Trim().Length == 0) { errCategory.Text = "Category is required. Pick one or type a new one."; ok = false; }

        // New tasks may not have a past deadline (existing tasks may, so old tasks can still be edited)
        if (taskId == null && dtpDeadline.Value.Date < DateTime.Today)
        {
            errDate.Text = "Deadline cannot be in the past for a new task.";
            ok = false;
        }
        return ok;
    }

    private void Save()
    {
        if (!ValidateForm()) return;

        var item = new TaskItem
        {
            Id = taskId ?? 0,
            OwnerId = existing?.OwnerId ?? Session.Current!.Id,
            Title = txtTitle.Text.Trim(),
            Description = txtDescription.Text.Trim(),
            Category = cmbCategory.Text.Trim(),
            Priority = cmbPriority.SelectedItem?.ToString() ?? "Medium",
            Deadline = dtpDeadline.Value.Date,
            Status = cmbStatus.SelectedItem?.ToString() ?? "Pending"
        };

        try
        {
            if (taskId == null) TaskRepository.Add(item);
            else TaskRepository.Update(item);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show("The task could not be saved.\n\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
