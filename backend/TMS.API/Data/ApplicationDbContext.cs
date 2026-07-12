using Microsoft.EntityFrameworkCore;
using TMS.API.Models;

namespace TMS.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Rank> Ranks => Set<Rank>();
    public DbSet<Designation> Designations => Set<Designation>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<WorkTask> WorkTasks => Set<WorkTask>();
    public DbSet<DailyReport> DailyReports => Set<DailyReport>();
    public DbSet<MonthlyRating> MonthlyRatings => Set<MonthlyRating>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---- Employee self-reference (Manager / DirectReports) ----
        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Manager)
            .WithMany(e => e.DirectReports)
            .HasForeignKey(e => e.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Designation)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DesignationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Rank)
            .WithMany()
            .HasForeignKey(e => e.RankId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Employee>().HasIndex(e => e.EmployeeCode).IsUnique();
        modelBuilder.Entity<Employee>().HasIndex(e => e.Email).IsUnique();

        // ---- Designation -> Rank ----
        modelBuilder.Entity<Designation>()
            .HasOne(d => d.Rank)
            .WithMany(r => r.Designations)
            .HasForeignKey(d => d.RankId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- WorkTask: two Employee FKs, both restricted to avoid multiple cascade paths ----
        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.AssignedTo)
            .WithMany(e => e.AssignedTasks)
            .HasForeignKey(t => t.AssignedToId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.AssignedBy)
            .WithMany(e => e.CreatedTasks)
            .HasForeignKey(t => t.AssignedById)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- DailyReport ----
        modelBuilder.Entity<DailyReport>()
            .HasOne(r => r.Employee)
            .WithMany(e => e.DailyReports)
            .HasForeignKey(r => r.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DailyReport>()
            .HasOne(r => r.ReviewedBy)
            .WithMany()
            .HasForeignKey(r => r.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DailyReport>()
            .HasOne(r => r.Task)
            .WithMany(t => t.DailyReports)
            .HasForeignKey(r => r.TaskId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- MonthlyRating ----
        modelBuilder.Entity<MonthlyRating>()
            .HasOne(m => m.Employee)
            .WithMany(e => e.MonthlyRatings)
            .HasForeignKey(m => m.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MonthlyRating>()
            .HasOne(m => m.RatedBy)
            .WithMany()
            .HasForeignKey(m => m.RatedById)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MonthlyRating>()
            .HasIndex(m => new { m.EmployeeId, m.Month, m.Year })
            .IsUnique();

        // ---- Seed reference data (Ranks / Departments / Designations) ----
        modelBuilder.Entity<Rank>().HasData(
            new Rank { Id = 1, Name = "Director", Level = 1 },
            new Rank { Id = 2, Name = "Manager", Level = 2 },
            new Rank { Id = 3, Name = "Team Lead", Level = 3 },
            new Rank { Id = 4, Name = "Senior Executive", Level = 4 },
            new Rank { Id = 5, Name = "Executive", Level = 5 }
        );

        modelBuilder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Engineering" },
            new Department { Id = 2, Name = "Sales" },
            new Department { Id = 3, Name = "Human Resources" }
        );

        modelBuilder.Entity<Designation>().HasData(
            new Designation { Id = 1, Title = "Engineering Director", RankId = 1, DesignationOrder = 0 },
            new Designation { Id = 2, Title = "Engineering Manager", RankId = 2, DesignationOrder = 0 },
            new Designation { Id = 3, Title = "Team Lead - Engineering", RankId = 3, DesignationOrder = 0 },
            new Designation { Id = 4, Title = "Senior Software Engineer", RankId = 4, DesignationOrder = 0 },
            new Designation { Id = 5, Title = "Software Engineer", RankId = 5, DesignationOrder = 0 },
            new Designation { Id = 6, Title = "Sales Director", RankId = 1, DesignationOrder = 0 },
            new Designation { Id = 7, Title = "Sales Manager", RankId = 2, DesignationOrder = 0 },
            new Designation { Id = 8, Title = "Sales Executive", RankId = 5, DesignationOrder = 0 },
            new Designation { Id = 9, Title = "HR Manager", RankId = 2, DesignationOrder = 0 },
            new Designation { Id = 10, Title = "HR Executive", RankId = 5, DesignationOrder = 0 }
        );
    }
}
