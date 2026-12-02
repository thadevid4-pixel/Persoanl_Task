namespace TaskPlanner;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            Db.Init();
        }
        catch (Exception ex)
        {
            MessageBox.Show("The database could not be created or opened.\n\n" + ex.Message,
                "Startup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Login -> Main -> (Logout returns to Login) loop
        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) break;

            using var main = new MainForm();
            main.ShowDialog();
            if (!main.LoggedOut) break;
        }
    }
}
