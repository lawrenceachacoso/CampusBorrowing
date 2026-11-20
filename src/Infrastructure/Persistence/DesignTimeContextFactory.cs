using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace CampusBorrowing.Infrastructure.Persistence;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CampusBorrowingDbContext>
{
    public CampusBorrowingDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets("c8bfa4d8-c5b8-47b0-9c5f-07118ad7ff09")
            .Build();

        var connectionString = config.GetConnectionString("CampusBorrowing")
            ?? throw new InvalidOperationException("Connection string 'CampusBorrowing' was not found in user-secrets.");

        var options = new DbContextOptionsBuilder<CampusBorrowingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new CampusBorrowingDbContext(options);
    }
}

