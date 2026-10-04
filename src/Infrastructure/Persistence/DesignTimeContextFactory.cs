using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CampusBorrowing.Infrastructure.Persistence;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CampusBorrowingDbContext>
{
    public CampusBorrowingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CampusBorrowingDbContext>()
            .UseSqlite($"Data Source={DatabasePaths.GetDatabasePath()}")
            .Options;

        return new CampusBorrowingDbContext(options);
    }
}