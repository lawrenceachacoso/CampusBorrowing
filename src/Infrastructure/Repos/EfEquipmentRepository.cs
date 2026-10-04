using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfEquipmentRepository : IEquipmentRepository
{
    private readonly CampusBorrowingDbContext _context;

    public EfEquipmentRepository(CampusBorrowingDbContext context)
    {
        _context = context;
    }

    public async Task<Equipment?> GetEquipmentAsync(int id)
    {
        return await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<Equipment>> GetAllAsync()
    {
        return await _context.Equipment
            .AsNoTracking()
            .OrderBy(e => e.Id)
            .ToListAsync();
    }

    public async Task UpdateAsync(Equipment equipment)
    {
        _context.Equipment.Update(equipment);
        await _context.SaveChangesAsync();
    }
    public async Task<List<Equipment>> GetAvailableAsync()
    {
        return await _context.Equipment
            .AsNoTracking()
            .Where(e => e.Availability)
            .OrderBy(e => e.Name)
            .ToListAsync();
    }   
}