namespace TMS.API.Models;

public enum ReportStatus
{
    Submitted = 0,
    Reviewed = 1,
    FlaggedForRevision = 2
}

public class DailyReport
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime ReportDate { get; set; } = DateTime.UtcNow.Date;
    public string WorkSummary { get; set; } = string.Empty;
    public double HoursSpent { get; set; }

    public int? TaskId { get; set; }        // optional link to a specific WorkTask
    public WorkTask? Task { get; set; }

    public ReportStatus Status { get; set; } = ReportStatus.Submitted;
    public int? ReviewedById { get; set; }
    public Employee? ReviewedBy { get; set; }
    public string? ReviewRemarks { get; set; }
}
