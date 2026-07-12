namespace TMS.API.Models;

public class MonthlyRating
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int Month { get; set; }   // 1-12
    public int Year { get; set; }

    // System-calculated from task completion rate, on-time rate, and
    // daily report consistency for the month. See RatingService.
    public double AutoScore { get; set; }

    // The reporting senior's qualitative score (0-100), optional override/supplement.
    public double? ManagerScore { get; set; }

    // Final published score shown to the employee (weighted blend, or manager override).
    public double FinalScore { get; set; }

    public string? Remarks { get; set; }

    public int? RatedById { get; set; }
    public Employee? RatedBy { get; set; }
    public DateTime? RatedDate { get; set; }
}
