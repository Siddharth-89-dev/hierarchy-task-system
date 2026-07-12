namespace TMS.API.Services;

public interface IRatingService
{
    /// <summary>
    /// Computes a 0-100 auto-score for an employee for the given month/year based on:
    ///   - Task completion rate (tasks completed vs assigned)      -> 50% weight
    ///   - On-time completion rate (completed before/at due date)  -> 30% weight
    ///   - Daily report consistency (reports filed vs working days)-> 20% weight
    /// Persists/updates the MonthlyRating row and returns the computed auto score.
    /// </summary>
    Task<double> ComputeAndSaveAutoScoreAsync(int employeeId, int month, int year);
}
