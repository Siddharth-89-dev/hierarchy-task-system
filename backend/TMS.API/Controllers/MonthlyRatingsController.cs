using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TMS.API.Data;
using TMS.API.DTOs;
using TMS.API.Services;

namespace TMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MonthlyRatingsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHierarchyService _hierarchy;
    private readonly IRatingService _rating;

    public MonthlyRatingsController(ApplicationDbContext db, IHierarchyService hierarchy, IRatingService rating)
    {
        _db = db;
        _hierarchy = hierarchy;
        _rating = rating;
    }

    private int CurrentEmployeeId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    private static MonthlyRatingDto ToDto(Models.MonthlyRating r) => new()
    {
        Id = r.Id,
        EmployeeId = r.EmployeeId,
        EmployeeName = r.Employee?.FullName ?? "",
        Month = r.Month,
        Year = r.Year,
        AutoScore = r.AutoScore,
        ManagerScore = r.ManagerScore,
        FinalScore = r.FinalScore,
        Remarks = r.Remarks,
        RatedByName = r.RatedBy?.FullName,
        RatedDate = r.RatedDate
    };

    /// <summary>Triggers (re)computation of the system auto-score for an employee/month, then returns it.</summary>
    [HttpPost("compute")]
    public async Task<ActionResult<MonthlyRatingDto>> Compute(int employeeId, int month, int year)
    {
        var isSenior = await _hierarchy.IsSeniorOfAsync(CurrentEmployeeId, employeeId);
        if (!isSenior) return Forbid("Only the reporting senior can compute this rating.");

        await _rating.ComputeAndSaveAutoScoreAsync(employeeId, month, year);

        var result = await _db.MonthlyRatings.Include(r => r.Employee).Include(r => r.RatedBy)
            .FirstAsync(r => r.EmployeeId == employeeId && r.Month == month && r.Year == year);
        return Ok(ToDto(result));
    }

    /// <summary>The reporting senior finalizes a qualitative score/remarks for the month.</summary>
    [HttpPost("{employeeId}/{year}/{month}/manager-rating")]
    public async Task<ActionResult<MonthlyRatingDto>> SubmitManagerRating(int employeeId, int year, int month, SubmitManagerRatingDto dto)
    {
        var isSenior = await _hierarchy.IsSeniorOfAsync(CurrentEmployeeId, employeeId);
        if (!isSenior) return Forbid("Only the reporting senior can rate this employee.");

        var rating = await _db.MonthlyRatings.FirstOrDefaultAsync(r => r.EmployeeId == employeeId && r.Month == month && r.Year == year);
        if (rating == null)
        {
            // Ensure an auto-score baseline exists first.
            await _rating.ComputeAndSaveAutoScoreAsync(employeeId, month, year);
            rating = await _db.MonthlyRatings.FirstAsync(r => r.EmployeeId == employeeId && r.Month == month && r.Year == year);
        }

        rating.ManagerScore = dto.ManagerScore;
        rating.Remarks = dto.Remarks;
        rating.RatedById = CurrentEmployeeId;
        rating.RatedDate = DateTime.UtcNow;
        rating.FinalScore = Math.Round((dto.ManagerScore * 0.6) + (rating.AutoScore * 0.4), 2);

        await _db.SaveChangesAsync();

        var result = await _db.MonthlyRatings.Include(r => r.Employee).Include(r => r.RatedBy).FirstAsync(r => r.Id == rating.Id);
        return Ok(ToDto(result));
    }

    [HttpGet("employee/{employeeId}")]
    public async Task<ActionResult<List<MonthlyRatingDto>>> GetForEmployee(int employeeId)
    {
        var ratings = await _db.MonthlyRatings.Include(r => r.Employee).Include(r => r.RatedBy)
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month)
            .ToListAsync();
        return Ok(ratings.Select(ToDto));
    }

    /// <summary>All ratings for the current user's subordinate tree, for a given month - the "team performance" view.</summary>
    [HttpGet("team")]
    public async Task<ActionResult<List<MonthlyRatingDto>>> GetTeamRatings([FromQuery] int month, [FromQuery] int year)
    {
        var subordinateIds = (await _hierarchy.GetAllSubordinatesAsync(CurrentEmployeeId)).Select(e => e.Id).ToList();
        var ratings = await _db.MonthlyRatings.Include(r => r.Employee).Include(r => r.RatedBy)
            .Where(r => subordinateIds.Contains(r.EmployeeId) && r.Month == month && r.Year == year)
            .ToListAsync();
        return Ok(ratings.Select(ToDto));
    }
}
