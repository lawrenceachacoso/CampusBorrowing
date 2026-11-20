using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Infrastructure.Persistence;
using CampusBorrowing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace CampusBorrowing.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        // A factory (not one shared DbContext): every repository call creates a short-lived
        // context and disposes it, which is safe for async code and avoids stale tracked data.
        services.AddDbContextFactory<CampusBorrowingDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
#if DEBUG
            options.LogTo(Console.WriteLine, new[] { RelationalEventId.CommandExecuted });
            options.EnableSensitiveDataLogging();
#endif
        });

        // Repositories hold no state of their own, so a single instance is fine.
        services.AddSingleton<IStudentRepository, EfStudentRepository>();
        services.AddSingleton<IEquipmentRepository, EfEquipmentRepository>();
        services.AddSingleton<IBorrowingRepository, EfBorrowingRepository>();

        return services;
    }

    public static void ApplyMigrations(this IServiceProvider provider)
    {
        var factory = provider.GetRequiredService<IDbContextFactory<CampusBorrowingDbContext>>();
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        DatabaseSeeder.Seed(db);
    }
}