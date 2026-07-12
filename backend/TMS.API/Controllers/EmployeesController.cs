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
public class EmployeesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHierarchyService _hierarchy;

    public EmployeesController(ApplicationDbContext db, IHierarchyService hierarchy)
    {
        _db = db;
        _hierarchy = hierarchy;
    }

    private static EmployeeDto ToDto(Employee e) => new()
    {
        Id = e.Id,
        EmployeeCode = e.EmployeeCode,
        FullName = e.FullName,
        Email = e.Email,
        DepartmentName = e.Department?.Name ?? "",
        DesignationTitle = e.Designation?.Title ?? "",
        RankName = e.Rank?.Name ?? "",
        RankLevel = e.Rank?.Level ?? 0,
        ManagerId = e.ManagerId,
        ManagerName = e.Manager?.FullName,
        IsActive = e.IsActive,
        DateOfJoining = e.DateOfJoining
    };

    [HttpGet]
    public async Task<ActionResult<List<EmployeeDto>>> GetAll([FromQuery] int? departmentId)
    {
        var query = _db.Employees
            .Include(e => e.Department).Include(e => e.Designation)
            .Include(e => e.Rank).Include(e => e.Manager)
            .AsQueryable();

        if (departmentId.HasValue) query = query.Where(e => e.DepartmentId == departmentId);

        var employees = await query.OrderBy(e => e.Rank!.Level).ThenBy(e => e.FullName).ToListAsync();
        return Ok(employees.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<EmployeeDto>> GetById(int id)
    {
        var employee = await _db.Employees
            .Include(e => e.Department).Include(e => e.Designation)
            .Include(e => e.Rank).Include(e => e.Manager)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null) return NotFound();
        return Ok(ToDto(employee));
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create(CreateEmployeeDto dto)
    {
        var designation = await _db.Designations.Include(d => d.Rank).FirstOrDefaultAsync(d => d.Id == dto.DesignationId);
        if (designation == null) return BadRequest("Invalid designation.");

        var employee = new Employee
        {
            EmployeeCode = $"EMP-{Guid.NewGuid().ToString()[..8].ToUpper()}",
            FullName = dto.FullName,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            DepartmentId = dto.DepartmentId,
            DesignationId = dto.DesignationId,
            RankId = designation.RankId,
            DateOfJoining = dto.DateOfJoining,
            IsActive = true
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(); // need employee.Id before resolving manager

        employee.ManagerId = dto.ManagerIdOverride ?? (await _hierarchy.ResolveManagerAsync(employee))?.Id;
        await _db.SaveChangesAsync();

        var created = await _db.Employees
            .Include(e => e.Department).Include(e => e.Designation).Include(e => e.Rank).Include(e => e.Manager)
            .FirstAsync(e => e.Id == employee.Id);

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, ToDto(created));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateEmployeeDto dto)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null) return NotFound();

        var designation = await _db.Designations.FirstOrDefaultAsync(d => d.Id == dto.DesignationId);
        if (designation == null) return BadRequest("Invalid designation.");

        employee.FullName = dto.FullName;
        employee.DepartmentId = dto.DepartmentId;
        employee.DesignationId = dto.DesignationId;
        employee.RankId = designation.RankId;
        employee.IsActive = dto.IsActive;

        employee.ManagerId = dto.ManagerIdOverride ?? (await _hierarchy.ResolveManagerAsync(employee))?.Id;

        await _db.SaveChangesAsync();
        // Department/rank may have shifted; keep everyone else in that department consistent.
        await _hierarchy.RecalculateDepartmentHierarchyAsync(employee.DepartmentId);

        return NoContent();
    }

    [HttpGet("{id}/subordinates")]
    public async Task<ActionResult<List<EmployeeDto>>> GetSubordinates(int id, [FromQuery] bool directOnly = false)
    {
        var list = directOnly
            ? await _hierarchy.GetDirectReportsAsync(id)
            : await _hierarchy.GetAllSubordinatesAsync(id);
        return Ok(list.Select(ToDto));
    }

    [HttpGet("{id}/reporting-chain")]
    public async Task<ActionResult<List<EmployeeDto>>> GetReportingChain(int id)
    {
        var chain = await _hierarchy.GetReportingChainAsync(id);
        return Ok(chain.Select(ToDto));
    }

    /// <summary>Full org tree for a department, rooted at its most senior employee(s).</summary>
    [HttpGet("org-chart")]
    public async Task<ActionResult<List<OrgNodeDto>>> GetOrgChart([FromQuery] int departmentId)
    {
        var employees = await _db.Employees
            .Include(e => e.Designation).Include(e => e.Rank)
            .Where(e => e.DepartmentId == departmentId && e.IsActive)
            .ToListAsync();

        var byId = employees.ToDictionary(e => e.Id);
        var nodes = employees.ToDictionary(e => e.Id, e => new OrgNodeDto
        {
            Id = e.Id,
            FullName = e.FullName,
            DesignationTitle = e.Designation?.Title ?? "",
            RankName = e.Rank?.Name ?? ""
        });

        var roots = new List<OrgNodeDto>();
        foreach (var e in employees)
        {
            if (e.ManagerId.HasValue && nodes.ContainsKey(e.ManagerId.Value))
                nodes[e.ManagerId.Value].DirectReports.Add(nodes[e.Id]);
            else
                roots.Add(nodes[e.Id]);
        }

        return Ok(roots);
    }

    [HttpPost("recalculate-hierarchy/{departmentId}")]
    public async Task<IActionResult> RecalculateHierarchy(int departmentId)
    {
        await _hierarchy.RecalculateDepartmentHierarchyAsync(departmentId);
        return NoContent();
    }
}
