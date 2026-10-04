using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Infrastructure.Persistence;
using CampusBorrowing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusBorrowing.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddDbContext<CampusBorrowingDbContext>(options =>
            options.UseSqlite($"Data Source={DatabasePaths.GetDatabasePath()}"));

        services.AddScoped<IStudentRepository, EfStudentRepository>();
        services.AddScoped<IEquipmentRepository, EfEquipmentRepository>();
        services.AddScoped<IBorrowingRepository, EfBorrowingRepository>();

        return services;
    }

    public static void ApplyMigrations(this IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusBorrowingDbContext>();
        db.Database.Migrate();
    }
}