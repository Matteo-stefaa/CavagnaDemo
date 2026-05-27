using CavagnaDemo.Data;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Tests.Helpers;

public static class DbContextFactory
{
    public static CavagnaDbContext Create()
    {
        var options = new DbContextOptionsBuilder<CavagnaDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        var db = new CavagnaDbContext(options);
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        return db;
    }
}
