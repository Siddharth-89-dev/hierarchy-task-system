namespace TMS.API.Models;

public class Employee
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;   // e.g. EMP-0001
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    public int DesignationId { get; set; }
    public Designation? Designation { get; set; }

    // Denormalized from Designation.Rank for fast querying/sorting.
    // Kept in sync by HierarchyService whenever Designation changes.
    public int RankId { get; set; }
    public Rank? Rank { get; set; }

    // Self-referencing FK: the immediate senior this employee reports to.
    // Auto-resolved by HierarchyService.ResolveManager(), but can be
    // manually overridden by HR (e.g. cross-department reporting).
    public int? ManagerId { get; set; }
    public Employee? Manager { get; set; }
    public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();

    public DateTime DateOfJoining { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<WorkTask> AssignedTasks { get; set; } = new List<WorkTask>();   // tasks given to this employee
    public ICollection<WorkTask> CreatedTasks { get; set; } = new List<WorkTask>();    // tasks this employee assigned to others
    public ICollection<DailyReport> DailyReports { get; set; } = new List<DailyReport>();
    public ICollection<MonthlyRating> MonthlyRatings { get; set; } = new List<MonthlyRating>();
}
