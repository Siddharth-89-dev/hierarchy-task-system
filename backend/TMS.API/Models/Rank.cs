namespace TMS.API.Models;

/// <summary>
/// Defines the organization-wide seniority scale.
/// Level is the authority number: LOWER value = MORE senior (e.g. 1 = Director, 5 = Trainee).
/// This, combined with Department, is what the HierarchyService uses to
/// build the junior-to-senior reporting chain.
/// </summary>
public class Rank
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;   // e.g. "Director", "Manager", "Team Lead", "Executive"
    public int Level { get; set; }                      // 1 = most senior

    public ICollection<Designation> Designations { get; set; } = new List<Designation>();
}
