using Microsoft.EntityFrameworkCore;
using TMS.API.Data;
using TMS.API.Models;

namespace TMS.API.Services;

public class HierarchyService : IHierarchyService
{
    private readonly ApplicationDbContext _db;
    private const int MaxChainDepth = 50; // safety guard against accidental cycles

    public HierarchyService(ApplicationDbContext db)
    {
        _db = db;
    }

   public async Task<Employee?> ResolveManagerAsync(Employee employee)
{
    // Don't rely on employee.Rank being loaded (it usually isn't - e.g. right
    // after creating a new employee, only RankId is set). Resolve the level
    // as a plain int first so EF never has to dereference a null navigation
    // property while building the query.
    var employeeRankLevel = employee.Rank?.Level
        ?? await _db.Ranks.Where(r => r.Id == employee.RankId).Select(r => r.Level).FirstOrDefaultAsync();

    // Candidates: active employees in the SAME department who are more senior
    // (lower Rank.Level) than this employee, excluding the employee itself.
    var candidates = await _db.Employees
        .Include(e => e.Rank)
        .Include(e => e.Designation)
        .Where(e => e.DepartmentId == employee.DepartmentId
                    && e.Id != employee.Id
                    && e.IsActive
                    && e.RankId != 0
                    && e.Rank!.Level < employeeRankLevel)
        .ToListAsync();

        if (candidates.Count == 0)
            return null; // this employee is the most senior in the department

        // Closest senior = the one with the HIGHEST Level among those still above
        // this employee (i.e. the next rank up, not the top of the org),
        // tie-broken by Designation.DesignationOrder (lower = more senior).
        var closestLevel = candidates.Max(c => c.Rank!.Level);

        return candidates
            .Where(c => c.Rank!.Level == closestLevel)
            .OrderBy(c => c.Designation?.DesignationOrder ?? int.MaxValue)
            .ThenBy(c => c.DateOfJoining) // stable tie-break: longer-serving senior wins
            .First();
    }

    public async Task<List<Employee>> GetDirectReportsAsync(int employeeId)
    {
        return await _db.Employees
            .Include(e => e.Designation)
            .Include(e => e.Department)
            .Where(e => e.ManagerId == employeeId && e.IsActive)
            .ToListAsync();
    }

    public async Task<List<Employee>> GetAllSubordinatesAsync(int employeeId)
    {
        var result = new List<Employee>();
        var queue = new Queue<int>();
        queue.Enqueue(employeeId);
        var visited = new HashSet<int> { employeeId };
        var depth = 0;

        while (queue.Count > 0 && depth < MaxChainDepth)
        {
            var levelSize = queue.Count;
            for (int i = 0; i < levelSize; i++)
            {
                var currentId = queue.Dequeue();
                var directReports = await GetDirectReportsAsync(currentId);
                foreach (var report in directReports)
                {
                    if (visited.Add(report.Id))
                    {
                        result.Add(report);
                        queue.Enqueue(report.Id);
                    }
                }
            }
            depth++;
        }

        return result;
    }

    public async Task<List<Employee>> GetReportingChainAsync(int employeeId)
    {
        var chain = new List<Employee>();
        var visited = new HashSet<int>();
        var currentId = (int?)employeeId;
        var depth = 0;

        while (currentId.HasValue && depth < MaxChainDepth)
        {
            if (!visited.Add(currentId.Value)) break; // cycle guard

            var current = await _db.Employees
                .Include(e => e.Designation)
                .Include(e => e.Department)
                .Include(e => e.Rank)
                .FirstOrDefaultAsync(e => e.Id == currentId.Value);

            if (current == null) break;

            chain.Add(current);
            currentId = current.ManagerId;
            depth++;
        }

        return chain; // chain[0] = the employee itself, last = top of org
    }

    public async Task<bool> IsSeniorOfAsync(int reviewerId, int subjectId)
    {
        if (reviewerId == subjectId) return true;

        var chain = await GetReportingChainAsync(subjectId);
        // chain[0] is the subject; anything after that is an ancestor (senior)
        return chain.Skip(1).Any(e => e.Id == reviewerId);
    }

    public async Task<bool> CanAssignTaskAsync(int assignerId, int assigneeId)
    {
        // A senior can assign to anyone in their subordinate tree (direct or indirect).
        // Self-assignment is also allowed.
        return await IsSeniorOfAsync(assignerId, assigneeId);
    }

    public async Task RecalculateDepartmentHierarchyAsync(int departmentId)
    {
        var employees = await _db.Employees
            .Include(e => e.Rank)
            .Include(e => e.Designation)
            .Where(e => e.DepartmentId == departmentId && e.IsActive)
            .ToListAsync();

        foreach (var emp in employees)
        {
            var manager = await ResolveManagerAsync(emp);
            emp.ManagerId = manager?.Id;
        }

        await _db.SaveChangesAsync();
    }
}
