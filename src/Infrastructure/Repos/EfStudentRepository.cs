using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfStudentRepository : IStudentRepository
{
    private readonly CampusBorrowingDbContext _context;

    public EfStudentRepository(CampusBorrowingDbContext context)
    {
        _context = context;
    }

    public async Task<Student?> GetStudentByIdAsync(int id)
    {
        return await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
    }
}