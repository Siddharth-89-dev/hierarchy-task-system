using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TMS.API.Data;
using TMS.API.DTOs;
using TMS.API.Models;
using TMS.API.Services;

namespace TMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DailyReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHierarchyService _hierarchy;

    public DailyReportsController(ApplicationDbContext db, IHierarchyService hierarchy)
    {
        _db = db;
        _hierarchy = hierarchy;
    }

    private int CurrentEmployeeId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    private static DailyReportDto ToDto(DailyReport r) => new()
    {
        Id = r.Id,
        EmployeeId = r.EmployeeId,
        EmployeeName = r.Employee?.FullName ?? "",
        ReportDate = r.ReportDate,
        WorkSummary = r.WorkSummary,
        HoursSpent = r.HoursSpent,
        TaskId = r.TaskId,
        Status = r.Status.ToString(),
        ReviewRemarks = r.ReviewRemarks
    };

    /// <summary>My own reports, or (?scope=team) reports filed by anyone under me, for review.</summary>
    [HttpGet]
    public async Task<ActionResult<List<DailyReportDto>>> GetAll([FromQuery] string scope = "mine", [FromQuery] DateTime? date = null)
    {
        var query = _db.DailyReports.Include(r => r.Employee).AsQueryable();

        if (scope == "team")
        {
            var subordinateIds = (await _hierarchy.GetAllSubordinatesAsync(CurrentEmployeeId)).Select(e => e.Id).ToList();
            query = query.Where(r => subordinateIds.Contains(r.EmployeeId));
        }
        else
        {
            query = query.Where(r => r.EmployeeId == CurrentEmployeeId);
        }

        if (date.HasValue) query = query.Where(r => r.ReportDate.Date == date.Value.Date);

        var reports = await query.OrderByDescending(r => r.ReportDate).ToListAsync();
        return Ok(reports.Select(ToDto));
    }

    [HttpPost]
    public async Task<ActionResult<DailyReportDto>> Create(CreateDailyReportDto dto)
    {
        var report = new DailyReport
        {
            EmployeeId = CurrentEmployeeId,
            ReportDate = dto.ReportDate,
            WorkSummary = dto.WorkSummary,
            HoursSpent = dto.HoursSpent,
            TaskId = dto.TaskId,
            Status = ReportStatus.Submitted
        };

        _db.DailyReports.Add(report);
        await _db.SaveChangesAsync();

        var created = await _db.DailyReports.Include(r => r.Employee).FirstAsync(r => r.Id == report.Id);
        return CreatedAtAction(nameof(GetAll), ToDto(created));
    }

    /// <summary>A senior reviews a subordinate's daily report.</summary>
    [HttpPatch("{id}/review")]
    public async Task<IActionResult> Review(int id, ReviewDailyReportDto dto)
    {
        var report = await _db.DailyReports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null) return NotFound();

        var isSenior = await _hierarchy.IsSeniorOfAsync(CurrentEmployeeId, report.EmployeeId);
        if (!isSenior) return Forbid("Only the reporting senior can review this report.");

        report.Status = dto.Status;
        report.ReviewRemarks = dto.ReviewRemarks;
        report.ReviewedById = CurrentEmployeeId;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
