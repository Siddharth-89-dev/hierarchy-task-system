using TMS.API.Models;

namespace TMS.API.DTOs;

public class TaskDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int AssignedToId { get; set; }
    public string AssignedToName { get; set; } = string.Empty;
    public int AssignedById { get; set; }
    public string AssignedByName { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
}

public class CreateTaskDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int AssignedToId { get; set; }   // AssignedById comes from the authenticated user
    public DateTime DueDate { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
}

public class UpdateTaskStatusDto
{
    public Models.TaskStatus Status { get; set; }
}

public class DailyReportDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; }
    public string WorkSummary { get; set; } = string.Empty;
    public double HoursSpent { get; set; }
    public int? TaskId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ReviewRemarks { get; set; }
}

public class CreateDailyReportDto
{
    public DateTime ReportDate { get; set; } = DateTime.UtcNow.Date;
    public string WorkSummary { get; set; } = string.Empty;
    public double HoursSpent { get; set; }
    public int? TaskId { get; set; }
}

public class ReviewDailyReportDto
{
    public ReportStatus Status { get; set; }
    public string? ReviewRemarks { get; set; }
}

public class MonthlyRatingDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public double AutoScore { get; set; }
    public double? ManagerScore { get; set; }
    public double FinalScore { get; set; }
    public string? Remarks { get; set; }
    public string? RatedByName { get; set; }
    public DateTime? RatedDate { get; set; }
}

public class SubmitManagerRatingDto
{
    public double ManagerScore { get; set; }
    public string? Remarks { get; set; }
}

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string RankName { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
