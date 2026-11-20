using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfStudentRepository : IStudentRepository
{
    private readonly IDbContextFactory<CampusBorrowingDbContext> _factory;

    public EfStudentRepository(IDbContextFactory<CampusBorrowingDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<Student?> GetStudentByIdAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
    }
}