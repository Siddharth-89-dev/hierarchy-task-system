using TMS.API.Models;
using TMS.API.Services;
using Xunit;

namespace TMS.API.Tests;

public class HierarchyServiceTests
{
    private static async Task<Employee> AddEmployee(
        Data.ApplicationDbContext db, string name, int deptId, int designationId, int rankId, DateTime joined)
    {
        var employee = new Employee
        {
            EmployeeCode = $"EMP-{Guid.NewGuid().ToString()[..6]}",
            FullName = name,
            Email = $"{Guid.NewGuid()}@test.com",
            PasswordHash = "x",
            DepartmentId = deptId,
            DesignationId = designationId,
            RankId = rankId,
            DateOfJoining = joined,
            IsActive = true
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

    [Fact]
    public async Task ResolveManager_PicksClosestSeniorInSameDepartment_NotTheTopOfTheChain()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        var director = await AddEmployee(db, "Director", 1, 1, 1, new DateTime(2018, 1, 1));
        var manager = await AddEmployee(db, "Manager", 1, 2, 2, new DateTime(2019, 1, 1));
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));

        var resolved = await svc.ResolveManagerAsync(engineer);

        Assert.NotNull(resolved);
        Assert.Equal(manager.Id, resolved!.Id); // closest senior, not the Director
    }

    [Fact]
    public async Task ResolveManager_ReturnsNull_ForMostSeniorEmployeeInDepartment()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        var director = await AddEmployee(db, "Director", 1, 1, 1, new DateTime(2018, 1, 1));
        await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));

        var resolved = await svc.ResolveManagerAsync(director);

        Assert.Null(resolved);
    }

    [Fact]
    public async Task ResolveManager_NeverCrossesDepartmentBoundaries()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        // Sales director is senior in rank, but Engineering has no more-senior employee.
        await AddEmployee(db, "Sales Director", 2, 6, 1, new DateTime(2017, 1, 1));
        var engineeringDirector = await AddEmployee(db, "Engineering Director", 1, 1, 1, new DateTime(2018, 1, 1));

        var resolved = await svc.ResolveManagerAsync(engineeringDirector);

        Assert.Null(resolved); // must NOT resolve to the Sales Director
    }

    [Fact]
    public async Task ResolveManager_TieBreaksByDesignationOrder_ThenSeniorityDate()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        // Two managers at the same Rank level (2); give one a lower (more senior) DesignationOrder.
        var seniorDesignation = new Models.Designation { Title = "Senior Manager", RankId = 2, DesignationOrder = 0 };
        var juniorDesignation = new Models.Designation { Title = "Associate Manager", RankId = 2, DesignationOrder = 5 };
        db.Designations.AddRange(seniorDesignation, juniorDesignation);
        await db.SaveChangesAsync();

        var managerA = await AddEmployee(db, "Manager A", 1, juniorDesignation.Id, 2, new DateTime(2019, 1, 1));
        var managerB = await AddEmployee(db, "Manager B", 1, seniorDesignation.Id, 2, new DateTime(2020, 1, 1));
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));

        var resolved = await svc.ResolveManagerAsync(engineer);

        Assert.Equal(managerB.Id, resolved!.Id); // lower DesignationOrder wins the tie
    }

    [Fact]
    public async Task GetReportingChain_WalksAllTheWayToTheTop()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        var director = await AddEmployee(db, "Director", 1, 1, 1, new DateTime(2018, 1, 1));
        var manager = await AddEmployee(db, "Manager", 1, 2, 2, new DateTime(2019, 1, 1));
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));

        manager.ManagerId = director.Id;
        engineer.ManagerId = manager.Id;
        await db.SaveChangesAsync();

        var chain = await svc.GetReportingChainAsync(engineer.Id);

        Assert.Equal(3, chain.Count);
        Assert.Equal(engineer.Id, chain[0].Id);
        Assert.Equal(manager.Id, chain[1].Id);
        Assert.Equal(director.Id, chain[2].Id);
    }

    [Fact]
    public async Task GetAllSubordinates_ReturnsDirectAndIndirectReports()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        var director = await AddEmployee(db, "Director", 1, 1, 1, new DateTime(2018, 1, 1));
        var manager = await AddEmployee(db, "Manager", 1, 2, 2, new DateTime(2019, 1, 1));
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));

        manager.ManagerId = director.Id;
        engineer.ManagerId = manager.Id;
        await db.SaveChangesAsync();

        var subordinates = await svc.GetAllSubordinatesAsync(director.Id);

        Assert.Equal(2, subordinates.Count);
        Assert.Contains(subordinates, e => e.Id == manager.Id);
        Assert.Contains(subordinates, e => e.Id == engineer.Id);
    }

    [Theory]
    [InlineData(true)]  // director over engineer -> senior
    [InlineData(false)] // engineer over director -> not senior
    public async Task IsSeniorOf_RespectsDirectionOfTheChain(bool directorIsReviewer)
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        var director = await AddEmployee(db, "Director", 1, 1, 1, new DateTime(2018, 1, 1));
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));
        engineer.ManagerId = director.Id;
        await db.SaveChangesAsync();

        var result = directorIsReviewer
            ? await svc.IsSeniorOfAsync(director.Id, engineer.Id)
            : await svc.IsSeniorOfAsync(engineer.Id, director.Id);

        Assert.Equal(directorIsReviewer, result);
    }

    [Fact]
    public async Task CanAssignTask_AllowsSelfAssignment()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));

        Assert.True(await svc.CanAssignTaskAsync(engineer.Id, engineer.Id));
    }

    [Fact]
    public async Task RecalculateDepartmentHierarchy_UpdatesManagerWhenAMoreSeniorPersonJoins()
    {
        using var db = TestDb.Create();
        var svc = new HierarchyService(db);

        var director = await AddEmployee(db, "Director", 1, 1, 1, new DateTime(2018, 1, 1));
        var engineer = await AddEmployee(db, "Engineer", 1, 5, 5, new DateTime(2023, 1, 1));
        await svc.RecalculateDepartmentHierarchyAsync(1);

        var reloaded = await db.Employees.FindAsync(engineer.Id);
        Assert.Equal(director.Id, reloaded!.ManagerId); // only senior so far

        // A Team Lead joins between them - the chain should shorten to point at them instead.
        var teamLead = await AddEmployee(db, "Team Lead", 1, 3, 3, new DateTime(2024, 1, 1));
        await svc.RecalculateDepartmentHierarchyAsync(1);

        reloaded = await db.Employees.FindAsync(engineer.Id);
        Assert.Equal(teamLead.Id, reloaded!.ManagerId);
    }
}
