using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfEquipmentRepository : IEquipmentRepository
{
    private readonly IDbContextFactory<CampusBorrowingDbContext> _factory;

    public EfEquipmentRepository(IDbContextFactory<CampusBorrowingDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<Equipment?> GetEquipmentAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Equipment.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<Equipment>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Equipment.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
    }

    public async Task<List<Equipment>> GetAvailableAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Equipment
            .AsNoTracking()
            .Where(e => e.Availability)
            .OrderBy(e => e.Name)
            .ToListAsync();
    }

    public async Task UpdateAsync(Equipment equipment)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Equipment.Update(equipment);
        await db.SaveChangesAsync();
    }
}