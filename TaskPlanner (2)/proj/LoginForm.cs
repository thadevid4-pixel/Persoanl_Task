using System.Runtime.InteropServices;

namespace TaskPlanner;

public class LoginForm : Form
{
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private readonly InputBox txtUser = new("user", false, "Username");
    private readonly InputBox txtPass = new("lock", true, "Password");
    private readonly RoundedButton btnLogin = new("Sign in", ButtonKind.Primary);
    private readonly Label lblError = new();
    private int attempts;

    public LoginForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(880, 540);
        BackColor = Color.White;
        Icon = Theme.AppIcon;
        Text = "Task Planner - Sign in";
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; };

        // ---------- right side: form ----------
        var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        right.MouseDown += DragForm;

        var close = new PictureBox
        {
            Image = Theme.Icon("close_d"),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(20, 20),
            Cursor = Cursors.Hand,
            BackColor = Color.White
        };
        close.Click += (_, _) => DialogResult = DialogResult.Cancel;

        var welcome = new Label
        {
            Text = "Welcome back",
            Font = Theme.F(24f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(60, 96)
        };
        var sub = new Label
        {
            Text = "Sign in to manage your tasks",
            Font = Theme.F(10.5f),
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(62, 144)
        };

        txtUser.SetBounds(60, 196, 360, 42);
        txtPass.SetBounds(60, 256, 360, 42);

        lblError.SetBounds(62, 308, 360, 22);
        lblError.Font = Theme.F(9.5f);
        lblError.ForeColor = Theme.Danger;
        lblError.Text = "";

        btnLogin.SetBounds(60, 340, 360, 48);
        btnLogin.Font = Theme.F(11f, FontStyle.Bold);
        btnLogin.Click += (_, _) => DoLogin();
        AcceptButton = btnLogin;

        var hint = new Label
        {
            Text = "Demo:  admin / Admin@123    staff / Staff@123",
            Font = Theme.F(9f),
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(62, 470)
        };

        right.Controls.AddRange(new Control[] { close, welcome, sub, txtUser, txtPass, lblError, btnLogin, hint });
        right.Resize += (_, _) => close.Location = new Point(right.Width - 44, 16);

        // ---------- left side: illustration ----------
        var left = new Panel
        {
            Dock = DockStyle.Left,
            Width = 400,
            BackgroundImage = Theme.Icon("hero"),
            BackgroundImageLayout = ImageLayout.Stretch,
            BackColor = Theme.Primary
        };
        left.MouseDown += DragForm;

        var logo = new PictureBox
        {
            Image = Theme.Icon("logo"),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(44, 44),
            Location = new Point(36, 34),
            BackColor = Color.Transparent
        };
        var brand = new Label
        {
            Text = "Task Planner",
            Font = Theme.F(15f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(88, 42)
        };
        var headline = new Label
        {
            Text = "Plan smarter.\nFinish faster.",
            Font = Theme.F(25f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(34, 410)
        };
        var tagline = new Label
        {
            Text = "Organize tasks by category, priority\nand deadline in one place.",
            Font = Theme.F(10.5f),
            ForeColor = ColorTranslator.FromHtml("#C7D2FE"),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(36, 484)
        };
        left.Controls.AddRange(new Control[] { logo, brand, headline, tagline });

        // Fill first, then Left (docking order)
        Controls.Add(right);
        Controls.Add(left);

        Shown += (_, _) => txtUser.FocusInput();
    }

    private void DragForm(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, 0xA1, 0x2, 0); // WM_NCLBUTTONDOWN, HTCAPTION
    }

    private void ShowError(string message) => lblError.Text = message;

    private void DoLogin()
    {
        ShowError("");
        var username = txtUser.Text.Trim();
        var password = txtPass.Text;

        if (username.Length == 0) { ShowError("Please enter your username."); txtUser.FocusInput(); return; }
        if (password.Length == 0) { ShowError("Please enter your password."); txtPass.FocusInput(); return; }

        try
        {
            var user = UserRepository.Authenticate(username, password);
            if (user == null)
            {
                attempts++;
                if (attempts >= 3)
                {
                    MessageBox.Show("Too many failed attempts. The application will close.", "Login failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    DialogResult = DialogResult.Cancel;
                    return;
                }
                ShowError($"Invalid username or password. Attempt {attempts} of 3.");
                txtPass.Text = "";
                txtPass.FocusInput();
                return;
            }

            Session.Current = user;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show("A database error occurred while signing in.\n\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
