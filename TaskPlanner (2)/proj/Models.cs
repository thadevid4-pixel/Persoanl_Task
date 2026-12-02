namespace TaskPlanner;

public record User(int Id, string Username, string Role);

/// <summary>Holds the currently logged-in user.</summary>
public static class Session
{
    public static User? Current { get; set; }
    public static bool IsAdmin => Current?.Role == "Admin";
}

public static class Lists
{
    public static readonly string[] Priorities = { "Low", "Medium", "High" };
    public static readonly string[] Statuses = { "Pending", "In Progress", "Completed" };
    public static readonly string[] DefaultCategories = { "Work", "Study", "Personal", "Health", "Finance" };
}

public class TaskItem
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Priority { get; set; } = "Medium";
    public DateTime Deadline { get; set; } = DateTime.Today;
    public string Status { get; set; } = "Pending";
}
