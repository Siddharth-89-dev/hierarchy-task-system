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
public class TasksController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHierarchyService _hierarchy;

    public TasksController(ApplicationDbContext db, IHierarchyService hierarchy)
    {
        _db = db;
        _hierarchy = hierarchy;
    }

    private int CurrentEmployeeId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    private static TaskDto ToDto(WorkTask t) => new()
    {
        Id = t.Id,
        Title = t.Title,
        Description = t.Description,
        AssignedToId = t.AssignedToId,
        AssignedToName = t.AssignedTo?.FullName ?? "",
        AssignedById = t.AssignedById,
        AssignedByName = t.AssignedBy?.FullName ?? "",
        AssignedDate = t.AssignedDate,
        DueDate = t.DueDate,
        CompletedDate = t.CompletedDate,
        Status = t.Status.ToString(),
        Priority = t.Priority.ToString()
    };

    /// <summary>Tasks assigned to me, tasks I assigned to others, or (with ?scope=team) everything in my subordinate tree.</summary>
    [HttpGet]
    public async Task<ActionResult<List<TaskDto>>> GetAll([FromQuery] string scope = "mine")
    {
        var query = _db.WorkTasks.Include(t => t.AssignedTo).Include(t => t.AssignedBy).AsQueryable();

        switch (scope)
        {
            case "assigned-by-me":
                query = query.Where(t => t.AssignedById == CurrentEmployeeId);
                break;
            case "team":
                var subordinateIds = (await _hierarchy.GetAllSubordinatesAsync(CurrentEmployeeId)).Select(e => e.Id).ToList();
                query = query.Where(t => subordinateIds.Contains(t.AssignedToId));
                break;
            default: // "mine"
                query = query.Where(t => t.AssignedToId == CurrentEmployeeId);
                break;
        }

        var tasks = await query.OrderByDescending(t => t.AssignedDate).ToListAsync();
        return Ok(tasks.Select(ToDto));
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(CreateTaskDto dto)
    {
        var assignerId = CurrentEmployeeId;

        // Core hierarchy rule: you may only assign work to yourself or someone
        // in your own subordinate tree (direct or indirect report).
        var canAssign = await _hierarchy.CanAssignTaskAsync(assignerId, dto.AssignedToId);
        if (!canAssign)
            return Forbid("You can only assign tasks to employees who report to you.");

        var task = new WorkTask
        {
            Title = dto.Title,
            Description = dto.Description,
            AssignedToId = dto.AssignedToId,
            AssignedById = assignerId,
            DueDate = dto.DueDate,
            Priority = dto.Priority,
            Status = Models.TaskStatus.Pending
        };

        _db.WorkTasks.Add(task);
        await _db.SaveChangesAsync();

        var created = await _db.WorkTasks.Include(t => t.AssignedTo).Include(t => t.AssignedBy).FirstAsync(t => t.Id == task.Id);
        return CreatedAtAction(nameof(GetAll), ToDto(created));
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateTaskStatusDto dto)
    {
        var task = await _db.WorkTasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound();

        // Only the assignee (doing the work) or the assigner/senior can change status.
        var isAssignee = task.AssignedToId == CurrentEmployeeId;
        var isSenior = await _hierarchy.IsSeniorOfAsync(CurrentEmployeeId, task.AssignedToId);
        if (!isAssignee && !isSenior) return Forbid();

        task.Status = dto.Status;
        if (dto.Status == Models.TaskStatus.Completed)
            task.CompletedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
