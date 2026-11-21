using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfEquipmentRepository : IEquipmentRepository
{
    private const string DuplicateIdentifierMessage =
        "Equipment with this identifier already exists (case and surrounding spaces are ignored).";
    private const string NotFoundMessage =
        "That equipment no longer exists. Refresh the list and select again.";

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

    public Task<OperationResult<Equipment>> RegisterAsync(Equipment equipment) =>
        TransactionalWrite.RunAsync<Equipment>(_factory, async db =>
        {
            if (await db.Equipment.AnyAsync(e => e.IdentifierKey == equipment.IdentifierKey))
                return OperationResult<Equipment>.Fail(OperationStatus.Rejected, DuplicateIdentifierMessage);

            db.Equipment.Add(equipment);
            await db.SaveChangesAsync();
            return OperationResult<Equipment>.Ok(equipment);
        }, DescribeUniqueViolation);

    public Task<OperationResult<Equipment>> UpdateDetailsAsync(
        int id, string identifier, string name, string? type, string? description) =>
        TransactionalWrite.RunAsync<Equipment>(_factory, async db =>
        {
            var equipment = await db.Equipment.FirstOrDefaultAsync(e => e.Id == id);
            if (equipment is null)
                return OperationResult<Equipment>.Fail(OperationStatus.Rejected, NotFoundMessage);

            var key = TextNormalizer.Key(identifier);
            if (await db.Equipment.AnyAsync(e => e.Id != id && e.IdentifierKey == key))
                return OperationResult<Equipment>.Fail(OperationStatus.Rejected, DuplicateIdentifierMessage);

            // UpdateDetails does not touch Availability: that changes only through borrow/return (BR-07).
            equipment.UpdateDetails(identifier, name, type, description);
            await db.SaveChangesAsync();
            return OperationResult<Equipment>.Ok(equipment);
        }, DescribeUniqueViolation);

    private static string? DescribeUniqueViolation(string? constraintName) =>
        constraintName == "IX_Equipment_IdentifierKey" ? DuplicateIdentifierMessage : null;
}
