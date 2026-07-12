namespace TMS.API.Models;

/// <summary>
/// A job title (e.g. "Senior Software Engineer"). Multiple designations can
/// map to the same Rank level. DesignationOrder breaks ties between two
/// designations that share a Rank, within the same department.
/// </summary>
public class Designation
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int RankId { get; set; }
    public Rank? Rank { get; set; }
    public int DesignationOrder { get; set; } = 0;  // lower = more senior, tie-breaker within same Rank

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
