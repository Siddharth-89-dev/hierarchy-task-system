using Microsoft.EntityFrameworkCore;
using TMS.API.Data;
using TMS.API.Models;

namespace TMS.API.Services;

public class RatingService : IRatingService
{
    private readonly ApplicationDbContext _db;

    public RatingService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<double> ComputeAndSaveAutoScoreAsync(int employeeId, int month, int year)
    {
        var periodStart = new DateTime(year, month, 1);
        var periodEnd = periodStart.AddMonths(1);

        // --- Task completion & on-time rate ---
        var tasks = await _db.WorkTasks
            .Where(t => t.AssignedToId == employeeId
                        && t.AssignedDate >= periodStart && t.AssignedDate < periodEnd)
            .ToListAsync();

        double completionRate = 0, onTimeRate = 0;
        if (tasks.Count > 0)
        {
            var completed = tasks.Where(t => t.Status == Models.TaskStatus.Completed).ToList();
            completionRate = (double)completed.Count / tasks.Count * 100;

            if (completed.Count > 0)
            {
                var onTime = completed.Count(t => t.CompletedDate.HasValue && t.CompletedDate.Value <= t.DueDate);
                onTimeRate = (double)onTime / completed.Count * 100;
            }
        }

        // --- Daily report consistency (against working days, Mon-Sat assumed) ---
        var reportsFiled = await _db.DailyReports
            .Where(r => r.EmployeeId == employeeId && r.ReportDate >= periodStart && r.ReportDate < periodEnd)
            .Select(r => r.ReportDate.Date)
            .Distinct()
            .CountAsync();

        int workingDays = 0;
        for (var d = periodStart; d < periodEnd && d <= DateTime.UtcNow; d = d.AddDays(1))
        {
            if (d.DayOfWeek != DayOfWeek.Sunday) workingDays++;
        }
        double reportConsistency = workingDays > 0 ? Math.Min(100.0, (double)reportsFiled / workingDays * 100) : 0;

        double autoScore = (completionRate * 0.5) + (onTimeRate * 0.3) + (reportConsistency * 0.2);
        autoScore = Math.Round(autoScore, 2);

        var rating = await _db.MonthlyRatings
            .FirstOrDefaultAsync(r => r.EmployeeId == employeeId && r.Month == month && r.Year == year);

        if (rating == null)
        {
            rating = new MonthlyRating
            {
                EmployeeId = employeeId,
                Month = month,
                Year = year,
                AutoScore = autoScore,
                FinalScore = autoScore
            };
            _db.MonthlyRatings.Add(rating);
        }
        else
        {
            rating.AutoScore = autoScore;
            // If a manager score already exists, blend 60% manager / 40% system;
            // otherwise the auto score stands as the final score until reviewed.
            rating.FinalScore = rating.ManagerScore.HasValue
                ? Math.Round((rating.ManagerScore.Value * 0.6) + (autoScore * 0.4), 2)
                : autoScore;
        }

        await _db.SaveChangesAsync();
        return autoScore;
    }
}
