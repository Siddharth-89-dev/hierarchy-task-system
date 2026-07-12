using TMS.API.Models;

namespace TMS.API.Services;

public interface IHierarchyService
{
    /// <summary>
    /// Auto-resolves the closest senior in the same department for this employee,
    /// based on Rank.Level (primary) and Designation.DesignationOrder (tie-break).
    /// Returns null if this employee is the most senior in their department (top of chain).
    /// </summary>
    Task<Employee?> ResolveManagerAsync(Employee employee);

    /// <summary>Direct + indirect subordinates (the whole subtree under this employee).</summary>
    Task<List<Employee>> GetAllSubordinatesAsync(int employeeId);

    /// <summary>Only direct reports.</summary>
    Task<List<Employee>> GetDirectReportsAsync(int employeeId);

    /// <summary>Walks ManagerId upward from this employee to the top of the org.</summary>
    Task<List<Employee>> GetReportingChainAsync(int employeeId);

    /// <summary>True if assignerId is the same person, the direct manager, or any senior ancestor of assigneeId.</summary>
    Task<bool> CanAssignTaskAsync(int assignerId, int assigneeId);

    /// <summary>True if reviewerId is a senior (anywhere up the chain) of subjectId.</summary>
    Task<bool> IsSeniorOfAsync(int reviewerId, int subjectId);

    /// <summary>Recomputes ManagerId for every employee in a department (call after org changes).</summary>
    Task RecalculateDepartmentHierarchyAsync(int departmentId);
}
