using System.Data;
using Microsoft.Data.Sqlite;

namespace TaskPlanner;

/// <summary>Administrator-only screen: view, add and delete users.</summary>
public class UsersForm : Form
{
    private readonly DataGridView grid = new();
    private readonly InputBox txtUser = new("user", false, "Username") { MaxLength = 30 };
    private readonly InputBox txtPass = new("lock", true, "Password (min 6 chars)");
    private readonly ComboBox cmbRole = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label lblError = new();

    public UsersForm()
    {
        if (!Session.IsAdmin)
        {
            MessageBox.Show("Only administrators can manage users.", "Access denied", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            Load += (_, _) => Close();
            return;
        }

        Text = "Manage Users";
        Icon = Theme.AppIcon;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(900, 640);
        MinimumSize = new Size(820, 560);
        BackColor = Theme.Background;
        Font = Theme.F(10f);

        var header = new HeaderBand { Title = "Manage Users", Subtitle = "Create staff or administrator accounts. Passwords are stored as salted hashes." };

        var body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(26, 22, 26, 22) };

        // ----- add-user card -----
        var addCard = new CardPanel { Dock = DockStyle.Top, Height = 132, Padding = new Padding(18) };
        addCard.Controls.Add(new Label { Text = "Add a new user", Font = Theme.F(12f, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Location = new Point(20, 14), BackColor = Color.White });
        txtUser.SetBounds(20, 52, 250, 42);
        txtPass.SetBounds(284, 52, 250, 42);
        Theme.StyleCombo(cmbRole, 110);
        cmbRole.Items.AddRange(new object[] { "Staff", "Admin" });
        cmbRole.SelectedIndex = 0;
        cmbRole.Location = new Point(548, 59);
        var btnAdd = new RoundedButton("Add user", ButtonKind.Primary, "plus") { Location = new Point(676, 52) };
        btnAdd.Click += (_, _) => AddUser();
        lblError.AutoSize = true;
        lblError.ForeColor = Theme.Danger;
        lblError.Font = Theme.F(9f);
        lblError.BackColor = Color.White;
        lblError.Location = new Point(22, 100);
        addCard.Controls.AddRange(new Control[] { txtUser, txtPass, cmbRole, btnAdd, lblError });

        // ----- users table card -----
        var listCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 12, 12) };
        Theme.StyleGrid(grid);
        grid.Dock = DockStyle.Fill;
        grid.RowTemplate.Height = 44;
        grid.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn c in grid.Columns) c.HeaderText = c.Name.ToUpperInvariant();
        };
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "Role") return;
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border);
            var text = e.Value?.ToString() ?? "";
            var color = text == "Admin" ? Theme.Violet : Theme.Info;
            using var f = Theme.F(8.5f, FontStyle.Bold);
            var size = TextRenderer.MeasureText(e.Graphics!, text, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            var r = new Rectangle(e.CellBounds.X + 10, e.CellBounds.Y + (e.CellBounds.Height - 26) / 2, size.Width + 24, 26);
            e.Graphics!.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var path = Theme.RoundRect(r, 13))
            using (var br = new SolidBrush(Color.FromArgb(30, color)))
                e.Graphics.FillPath(br, path);
            TextRenderer.DrawText(e.Graphics, text, f, r, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
        };

        var actions = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.White, Padding = new Padding(8, 12, 0, 0) };
        var btnDelete = new RoundedButton("Delete selected", ButtonKind.DangerSoft, "trash") { Location = new Point(8, 12) };
        btnDelete.Click += (_, _) => DeleteUser();
        actions.Controls.Add(btnDelete);

        listCard.Controls.Add(grid);
        listCard.Controls.Add(actions);

        // Fill first, then Top (docking order); a small spacer separates the two cards
        body.Controls.Add(listCard);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 16, BackColor = Theme.Background });
        body.Controls.Add(addCard);

        Controls.Add(body);
        Controls.Add(header);
        LoadUsers();
    }

    private void LoadUsers()
    {
        try
        {
            grid.DataSource = UserRepository.GetAll();
            if (grid.Columns.Contains("Id")) grid.Columns["Id"]!.Visible = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not load users.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddUser()
    {
        lblError.Text = "";
        var username = txtUser.Text.Trim();
        var password = txtPass.Text;

        if (username.Length < 3) { lblError.Text = "Username must be at least 3 characters."; txtUser.FocusInput(); return; }
        if (password.Length < 6) { lblError.Text = "Password must be at least 6 characters."; txtPass.FocusInput(); return; }

        try
        {
            UserRepository.Add(username, password, cmbRole.SelectedItem!.ToString()!);
            txtUser.Text = "";
            txtPass.Text = "";
            LoadUsers();
            MessageBox.Show("User added successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            lblError.Text = $"The username \"{username}\" already exists. Please choose another.";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not add the user.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteUser()
    {
        if (grid.CurrentRow == null)
        {
            MessageBox.Show("Please select a user first.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var id = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
        var name = grid.CurrentRow.Cells["Username"].Value?.ToString();
        var role = grid.CurrentRow.Cells["Role"].Value?.ToString();

        if (id == Session.Current!.Id)
        {
            MessageBox.Show("You cannot delete the account you are logged in with.", "Not allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (role == "Admin" && UserRepository.AdminCount() <= 1)
        {
            MessageBox.Show("You cannot delete the last administrator.", "Not allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show($"Delete user \"{name}\" and ALL of their tasks?\nThis cannot be undone.", "Confirm delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        try
        {
            UserRepository.Delete(id);
            LoadUsers();
            MessageBox.Show("User deleted.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not delete the user.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
