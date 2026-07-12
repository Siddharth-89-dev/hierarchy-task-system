using Microsoft.EntityFrameworkCore;
using TMS.API.Data;

namespace TMS.API.Tests;

public static class TestDb
{
    /// <summary>
    /// Each test gets its own uniquely-named in-memory database so tests never
    /// bleed state into each other. Ranks/Departments/Designations come from
    /// the HasData seed in ApplicationDbContext.OnModelCreating.
    /// </summary>
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
