namespace TMS.API.DTOs;

public class EmployeeDto
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string DesignationTitle { get; set; } = string.Empty;
    public string RankName { get; set; } = string.Empty;
    public int RankLevel { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public bool IsActive { get; set; }
    public DateTime DateOfJoining { get; set; }
}

public class CreateEmployeeDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public int DesignationId { get; set; }
    public DateTime DateOfJoining { get; set; } = DateTime.UtcNow.Date;

    // Optional manual override; if null the HierarchyService auto-resolves it.
    public int? ManagerIdOverride { get; set; }
}

public class UpdateEmployeeDto
{
    public string FullName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public int DesignationId { get; set; }
    public bool IsActive { get; set; }
    public int? ManagerIdOverride { get; set; }
}

public class OrgNodeDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string DesignationTitle { get; set; } = string.Empty;
    public string RankName { get; set; } = string.Empty;
    public List<OrgNodeDto> DirectReports { get; set; } = new();
}
