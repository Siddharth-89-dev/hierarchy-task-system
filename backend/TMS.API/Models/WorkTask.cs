namespace TMS.API.Models;

public enum TaskStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Overdue = 3,
    Cancelled = 4
}

public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

// Named "WorkTask" (not "Task") to avoid clashing with System.Threading.Tasks.Task.
public class WorkTask
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int AssignedToId { get; set; }
    public Employee? AssignedTo { get; set; }

    public int AssignedById { get; set; }
    public Employee? AssignedBy { get; set; }

    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }

    public TaskStatus Status { get; set; } = TaskStatus.Pending;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public ICollection<DailyReport> DailyReports { get; set; } = new List<DailyReport>();
}
