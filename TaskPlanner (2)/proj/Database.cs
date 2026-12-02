using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace TaskPlanner;

public static class Db
{
    private static readonly string DbPath = Path.Combine(AppContext.BaseDirectory, "planner.db");

    /// <summary>
    /// Copies a reader into a DataTable without schema constraints.
    /// (DataTable.Load can throw "Failed to enable constraints" with SQLite joins and GROUP BY.)
    /// </summary>
    public static void Fill(DataTable dt, SqliteDataReader r)
    {
        for (int i = 0; i < r.FieldCount; i++)
        {
            Type type;
            try { type = r.GetFieldType(i) ?? typeof(object); }
            catch { type = typeof(object); }
            dt.Columns.Add(r.GetName(i), type);
        }
        dt.BeginLoadData();
        var values = new object[r.FieldCount];
        while (r.Read())
        {
            r.GetValues(values);
            dt.Rows.Add(values);
        }
        dt.EndLoadData();
    }

    public static SqliteConnection Open()
    {
        var c = new SqliteConnection($"Data Source={DbPath}");
        c.Open();
        using var pragma = c.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return c;
    }

    /// <summary>Creates tables and seeds default accounts on first run.</summary>
    public static void Init()
    {
        long userCount;
        using (var c = Open())
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Users(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
    PasswordHash TEXT NOT NULL,
    Role TEXT NOT NULL CHECK(Role IN ('Admin','Staff')));
CREATE TABLE IF NOT EXISTS Tasks(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OwnerId INTEGER NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    Title TEXT NOT NULL,
    Description TEXT,
    Category TEXT NOT NULL,
    Priority TEXT NOT NULL,
    Deadline TEXT NOT NULL,
    Status TEXT NOT NULL);";
            cmd.ExecuteNonQuery();
            cmd.CommandText = "SELECT COUNT(*) FROM Users";
            userCount = (long)cmd.ExecuteScalar()!;
        }

        if (userCount == 0)
        {
            UserRepository.Add("admin", "Admin@123", "Admin");
            UserRepository.Add("staff", "Staff@123", "Staff");

            // Sample data for the staff account so the grid is not empty
            var staff = UserRepository.Authenticate("staff", "Staff@123")!;
            var today = DateTime.Today;
            TaskRepository.Add(new TaskItem { OwnerId = staff.Id, Title = "Finish C# assignment", Category = "Study", Priority = "High", Deadline = today.AddDays(3), Status = "In Progress" });
            TaskRepository.Add(new TaskItem { OwnerId = staff.Id, Title = "Buy groceries", Category = "Personal", Priority = "Low", Deadline = today.AddDays(1), Status = "Pending" });
            TaskRepository.Add(new TaskItem { OwnerId = staff.Id, Title = "Submit report", Category = "Work", Priority = "Medium", Deadline = today.AddDays(-2), Status = "Pending" });
            TaskRepository.Add(new TaskItem { OwnerId = staff.Id, Title = "Gym session", Category = "Health", Priority = "Low", Deadline = today, Status = "Completed" });
        }
    }
}

/// <summary>PBKDF2 password hashing with a random salt per user.</summary>
public static class PasswordHasher
{
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

public static class UserRepository
{
    public static User? Authenticate(string username, string password)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, Username, PasswordHash, Role FROM Users WHERE Username = $u";
        cmd.Parameters.AddWithValue("$u", username);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return PasswordHasher.Verify(password, r.GetString(2))
            ? new User(r.GetInt32(0), r.GetString(1), r.GetString(3))
            : null;
    }

    public static DataTable GetAll()
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, Username, Role FROM Users ORDER BY Username";
        var dt = new DataTable();
        using var r = cmd.ExecuteReader();
        Db.Fill(dt, r);
        return dt;
    }

    /// <summary>Throws SqliteException (ErrorCode 19) if the username already exists.</summary>
    public static void Add(string username, string password, string role)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Users(Username, PasswordHash, Role) VALUES($u, $p, $r)";
        cmd.Parameters.AddWithValue("$u", username);
        cmd.Parameters.AddWithValue("$p", PasswordHasher.Hash(password));
        cmd.Parameters.AddWithValue("$r", role);
        cmd.ExecuteNonQuery();
    }

    public static int AdminCount()
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Role = 'Admin'";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public static void Delete(int id)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Users WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}

public static class TaskRepository
{
    private const string DateFormat = "yyyy-MM-dd";
    private static string Today => DateTime.Today.ToString(DateFormat);

    /// <summary>Staff see only their own tasks; admins see everyone's.</summary>
    public static DataTable Search(string? keyword, string? category, string? priority, string? status, bool overdueOnly)
    {
        var sql = new StringBuilder(
            "SELECT t.Id, t.Title, t.Category, t.Priority, t.Deadline, t.Status, u.Username AS Owner " +
            "FROM Tasks t JOIN Users u ON u.Id = t.OwnerId WHERE 1 = 1");
        using var c = Db.Open();
        using var cmd = c.CreateCommand();

        if (!Session.IsAdmin)
        {
            sql.Append(" AND t.OwnerId = $owner");
            cmd.Parameters.AddWithValue("$owner", Session.Current!.Id);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sql.Append(" AND (t.Title LIKE $kw OR t.Description LIKE $kw)");
            cmd.Parameters.AddWithValue("$kw", "%" + keyword + "%");
        }
        if (category != null) { sql.Append(" AND t.Category = $cat"); cmd.Parameters.AddWithValue("$cat", category); }
        if (priority != null) { sql.Append(" AND t.Priority = $pri"); cmd.Parameters.AddWithValue("$pri", priority); }
        if (status != null) { sql.Append(" AND t.Status = $st"); cmd.Parameters.AddWithValue("$st", status); }
        if (overdueOnly)
        {
            sql.Append(" AND t.Status <> 'Completed' AND t.Deadline < $today");
            cmd.Parameters.AddWithValue("$today", Today);
        }
        sql.Append(" ORDER BY CASE t.Priority WHEN 'High' THEN 1 WHEN 'Medium' THEN 2 ELSE 3 END, t.Deadline");

        cmd.CommandText = sql.ToString();
        var dt = new DataTable();
        using var r = cmd.ExecuteReader();
        Db.Fill(dt, r);
        return dt;
    }

    public static TaskItem? GetById(int id)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, OwnerId, Title, Description, Category, Priority, Deadline, Status FROM Tasks WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new TaskItem
        {
            Id = r.GetInt32(0),
            OwnerId = r.GetInt32(1),
            Title = r.GetString(2),
            Description = r.IsDBNull(3) ? "" : r.GetString(3),
            Category = r.GetString(4),
            Priority = r.GetString(5),
            Deadline = DateTime.ParseExact(r.GetString(6), DateFormat, null),
            Status = r.GetString(7)
        };
    }

    public static void Add(TaskItem t)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO Tasks(OwnerId, Title, Description, Category, Priority, Deadline, Status)
                            VALUES($o, $t, $d, $c, $p, $dl, $s)";
        Fill(cmd, t);
        cmd.Parameters.AddWithValue("$o", t.OwnerId);
        cmd.ExecuteNonQuery();
    }

    public static void Update(TaskItem t)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"UPDATE Tasks SET Title=$t, Description=$d, Category=$c, Priority=$p, Deadline=$dl, Status=$s
                            WHERE Id=$id" + OwnerClause(cmd);
        Fill(cmd, t);
        cmd.Parameters.AddWithValue("$id", t.Id);
        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("Task not found or you do not have permission to change it.");
    }

    public static void SetStatus(int id, string status)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET Status=$s WHERE Id=$id" + OwnerClause(cmd);
        cmd.Parameters.AddWithValue("$s", status);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM Tasks WHERE Id=$id" + OwnerClause(cmd);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static List<string> Categories()
    {
        var list = new List<string>();
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT Category FROM Tasks ORDER BY Category";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    /// <summary>Overall counts used by the dashboard and the summary report.</summary>
    public static (int Total, int Completed, int InProgress, int Pending, int Overdue) Totals()
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT COUNT(*),
            COALESCE(SUM(Status='Completed'),0),
            COALESCE(SUM(Status='In Progress'),0),
            COALESCE(SUM(Status='Pending'),0),
            COALESCE(SUM(Status<>'Completed' AND Deadline < $today),0)
            FROM Tasks WHERE 1=1" + OwnerFilter(cmd);
        cmd.Parameters.AddWithValue("$today", Today);
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4));
    }

    /// <summary>Number of unfinished tasks due today.</summary>
    public static int DueToday()
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Tasks WHERE Status <> 'Completed' AND Deadline = $today" + OwnerFilter(cmd);
        cmd.Parameters.AddWithValue("$today", Today);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>Summary report: one row per category.</summary>
    public static DataTable SummaryByCategory()
    {
        using var c = Db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT Category,
            COUNT(*) AS Total,
            SUM(Status='Completed') AS Completed,
            SUM(Status<>'Completed') AS Open,
            SUM(Status<>'Completed' AND Deadline < $today) AS Overdue
            FROM Tasks WHERE 1=1" + OwnerFilter(cmd) + " GROUP BY Category ORDER BY Category";
        cmd.Parameters.AddWithValue("$today", Today);
        var dt = new DataTable();
        using var r = cmd.ExecuteReader();
        Db.Fill(dt, r);
        return dt;
    }

    // ---- helpers ----
    private static void Fill(SqliteCommand cmd, TaskItem t)
    {
        cmd.Parameters.AddWithValue("$t", t.Title);
        cmd.Parameters.AddWithValue("$d", t.Description);
        cmd.Parameters.AddWithValue("$c", t.Category);
        cmd.Parameters.AddWithValue("$p", t.Priority);
        cmd.Parameters.AddWithValue("$dl", t.Deadline.ToString(DateFormat));
        cmd.Parameters.AddWithValue("$s", t.Status);
    }

    // Staff can only modify their own rows; admins can modify any.
    private static string OwnerClause(SqliteCommand cmd)
    {
        if (Session.IsAdmin) return "";
        cmd.Parameters.AddWithValue("$owner", Session.Current!.Id);
        return " AND OwnerId = $owner";
    }

    private static string OwnerFilter(SqliteCommand cmd) => OwnerClause(cmd);
}
