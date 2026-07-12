using TMS.API.Models;
using TMS.API.Services;
using Xunit;

namespace TMS.API.Tests;

public class RatingServiceTests
{
    // Use a month fully in the past so "workingDays elapsed" always equals the
    // whole month, regardless of when the test suite happens to run.
    private const int TestYear = 2024;
    private const int TestMonth = 1; // January 2024: 31 days, 4 Sundays -> 27 working days

    private static int ExpectedWorkingDays()
    {
        var start = new DateTime(TestYear, TestMonth, 1);
        var end = start.AddMonths(1);
        var count = 0;
        for (var d = start; d < end; d = d.AddDays(1))
            if (d.DayOfWeek != DayOfWeek.Sunday) count++;
        return count;
    }

    private static async Task<Employee> AddEmployee(Data.ApplicationDbContext db)
    {
        var employee = new Employee
        {
            EmployeeCode = $"EMP-{Guid.NewGuid().ToString()[..6]}",
            FullName = "Test Employee",
            Email = $"{Guid.NewGuid()}@test.com",
            PasswordHash = "x",
            DepartmentId = 1,
            DesignationId = 5,
            RankId = 5,
            DateOfJoining = new DateTime(2022, 1, 1),
            IsActive = true
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

    [Fact]
    public async Task NoActivity_ProducesZeroScore()
    {
        using var db = TestDb.Create();
        var employee = await AddEmployee(db);
        var svc = new RatingService(db);

        var score = await svc.ComputeAndSaveAutoScoreAsync(employee.Id, TestMonth, TestYear);

        Assert.Equal(0, score);
    }

    [Fact]
    public async Task FullCompletionOnTimePlusFullReporting_ScoresNearPerfect()
    {
        using var db = TestDb.Create();
        var employee = await AddEmployee(db);
        var assigner = await AddEmployee(db);

        var assignedDate = new DateTime(TestYear, TestMonth, 5);
        db.WorkTasks.Add(new WorkTask
        {
            Title = "Ship feature",
            AssignedToId = employee.Id,
            AssignedById = assigner.Id,
            AssignedDate = assignedDate,
            DueDate = assignedDate.AddDays(5),
            CompletedDate = assignedDate.AddDays(3), // before due date
            Status = Models.TaskStatus.Completed
        });

        // File a report for every working day in the month.
        var start = new DateTime(TestYear, TestMonth, 1);
        var end = start.AddMonths(1);
        for (var d = start; d < end; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Sunday) continue;
            db.DailyReports.Add(new DailyReport
            {
                EmployeeId = employee.Id,
                ReportDate = d,
                WorkSummary = "Worked on shipping the feature.",
                HoursSpent = 8
            });
        }
        await db.SaveChangesAsync();

        var svc = new RatingService(db);
        var score = await svc.ComputeAndSaveAutoScoreAsync(employee.Id, TestMonth, TestYear);

        // completion 100% (*0.5) + on-time 100% (*0.3) + reporting 100% (*0.2) = 100
        Assert.Equal(100, score, precision: 1);
    }

    [Fact]
    public async Task PartialCompletion_WeightsEachComponentCorrectly()
    {
        using var db = TestDb.Create();
        var employee = await AddEmployee(db);
        var assigner = await AddEmployee(db);

        var assignedDate = new DateTime(TestYear, TestMonth, 5);

        // Task 1: completed on time.
        db.WorkTasks.Add(new WorkTask
        {
            Title = "Task A", AssignedToId = employee.Id, AssignedById = assigner.Id,
            AssignedDate = assignedDate, DueDate = assignedDate.AddDays(5),
            CompletedDate = assignedDate.AddDays(2), Status = Models.TaskStatus.Completed
        });
        // Task 2: still pending -> drags completion rate to 50%.
        db.WorkTasks.Add(new WorkTask
        {
            Title = "Task B", AssignedToId = employee.Id, AssignedById = assigner.Id,
            AssignedDate = assignedDate, DueDate = assignedDate.AddDays(10),
            Status = Models.TaskStatus.Pending
        });

        // File reports for exactly half the working days.
        var workingDays = ExpectedWorkingDays();
        var start = new DateTime(TestYear, TestMonth, 1);
        var filed = 0;
        for (var d = start; d < start.AddMonths(1) && filed < workingDays / 2; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Sunday) continue;
            db.DailyReports.Add(new DailyReport { EmployeeId = employee.Id, ReportDate = d, WorkSummary = "Progress update.", HoursSpent = 8 });
            filed++;
        }
        await db.SaveChangesAsync();

        var svc = new RatingService(db);
        var score = await svc.ComputeAndSaveAutoScoreAsync(employee.Id, TestMonth, TestYear);

        double expectedCompletion = 50.0;                                  // 1 of 2 tasks completed
        double expectedOnTime = 100.0;                                     // the 1 completed task was on time
        double expectedReporting = Math.Min(100.0, (double)filed / workingDays * 100);
        double expected = Math.Round(expectedCompletion * 0.5 + expectedOnTime * 0.3 + expectedReporting * 0.2, 2);

        Assert.Equal(expected, score, precision: 1);
    }

    [Fact]
    public async Task ManagerScore_BlendsSixtyFortyWithAutoScoreOnRecompute()
    {
        using var db = TestDb.Create();
        var employee = await AddEmployee(db);
        var svc = new RatingService(db);

        // No tasks/reports -> auto score 0 initially.
        await svc.ComputeAndSaveAutoScoreAsync(employee.Id, TestMonth, TestYear);

        var rating = db.MonthlyRatings.First(r => r.EmployeeId == employee.Id);
        rating.ManagerScore = 90;
        rating.FinalScore = 90; // as the controller would set on first submission (no auto history yet)
        await db.SaveChangesAsync();

        // Recomputing later (e.g. more tasks completed) should re-blend 60% manager / 40% system.
        var assignedDate = new DateTime(TestYear, TestMonth, 5);
        var assigner = await AddEmployee(db);
        db.WorkTasks.Add(new WorkTask
        {
            Title = "Task", AssignedToId = employee.Id, AssignedById = assigner.Id,
            AssignedDate = assignedDate, DueDate = assignedDate.AddDays(5),
            CompletedDate = assignedDate.AddDays(2), Status = Models.TaskStatus.Completed
        });
        await db.SaveChangesAsync();

        var newAutoScore = await svc.ComputeAndSaveAutoScoreAsync(employee.Id, TestMonth, TestYear);
        var updated = db.MonthlyRatings.First(r => r.EmployeeId == employee.Id);

        var expectedFinal = Math.Round((90 * 0.6) + (newAutoScore * 0.4), 2);
        Assert.Equal(expectedFinal, updated.FinalScore, precision: 2);
    }
}
