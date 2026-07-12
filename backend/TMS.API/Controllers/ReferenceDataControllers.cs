using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TMS.API.Data;
using TMS.API.Models;

namespace TMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public DepartmentsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Department>>> GetAll() => Ok(await _db.Departments.ToListAsync());

    [HttpPost]
    public async Task<ActionResult<Department>> Create(Department department)
    {
        _db.Departments.Add(department);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), department);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RanksController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public RanksController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Rank>>> GetAll() =>
        Ok(await _db.Ranks.OrderBy(r => r.Level).ToListAsync());
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DesignationsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public DesignationsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Designation>>> GetAll([FromQuery] int? rankId)
    {
        var query = _db.Designations.Include(d => d.Rank).AsQueryable();
        if (rankId.HasValue) query = query.Where(d => d.RankId == rankId);
        return Ok(await query.ToListAsync());
    }

    [HttpPost]
    public async Task<ActionResult<Designation>> Create(Designation designation)
    {
        _db.Designations.Add(designation);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), designation);
    }
}
