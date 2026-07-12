using TMS.API.Models;
using TMS.API.Services;

namespace TMS.API.Data;

/// <summary>
/// Call DbInitializer.SeedAsync(app) once at startup (see Program.cs comment)
/// to create a demo Engineering team so you can log in and try the API immediately.
/// All demo accounts use password: Passw0rd!
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext db, IHierarchyService hierarchy)
    {
        if (db.Employees.Any()) return; // already seeded

        const string demoPassword = "Passw0rd!";
        string Hash() => BCrypt.Net.BCrypt.HashPassword(demoPassword);

        var director = new Employee
        {
            EmployeeCode = "EMP-DIR001", FullName = "Anita Sharma", Email = "anita.sharma@company.com",
            PasswordHash = Hash(), DepartmentId = 1, DesignationId = 1, RankId = 1,
            DateOfJoining = new DateTime(2018, 1, 10), IsActive = true
        };
        db.Employees.Add(director);
        await db.SaveChangesAsync();

        var manager = new Employee
        {
            EmployeeCode = "EMP-MGR001", FullName = "Rahul Mehta", Email = "rahul.mehta@company.com",
            PasswordHash = Hash(), DepartmentId = 1, DesignationId = 2, RankId = 2,
            DateOfJoining = new DateTime(2019, 3, 5), IsActive = true
        };
        db.Employees.Add(manager);
        await db.SaveChangesAsync();

        var teamLead = new Employee
        {
            EmployeeCode = "EMP-TL001", FullName = "Priya Nair", Email = "priya.nair@company.com",
            PasswordHash = Hash(), DepartmentId = 1, DesignationId = 3, RankId = 3,
            DateOfJoining = new DateTime(2020, 6, 15), IsActive = true
        };
        db.Employees.Add(teamLead);
        await db.SaveChangesAsync();

        var senior = new Employee
        {
            EmployeeCode = "EMP-SSE001", FullName = "Karan Verma", Email = "karan.verma@company.com",
            PasswordHash = Hash(), DepartmentId = 1, DesignationId = 4, RankId = 4,
            DateOfJoining = new DateTime(2021, 2, 20), IsActive = true
        };
        db.Employees.Add(senior);
        await db.SaveChangesAsync();

        var junior = new Employee
        {
            EmployeeCode = "EMP-SE001", FullName = "Divya Iyer", Email = "divya.iyer@company.com",
            PasswordHash = Hash(), DepartmentId = 1, DesignationId = 5, RankId = 5,
            DateOfJoining = new DateTime(2023, 8, 1), IsActive = true
        };
        db.Employees.Add(junior);
        await db.SaveChangesAsync();

        // Auto-resolve the whole department's manager chain in one pass.
        await hierarchy.RecalculateDepartmentHierarchyAsync(1);
    }
}
