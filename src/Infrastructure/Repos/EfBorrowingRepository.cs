using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfBorrowingRepository : IBorrowingRepository
{
    private readonly CampusBorrowingDbContext _context;

    public EfBorrowingRepository(CampusBorrowingDbContext context)
    {
        _context = context;
    }

    public async Task<Borrowing?> GetBorrowingAsync(int id)
    {
        return await _context.Borrowings
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<List<Borrowing>> GetActiveBorrowingByStudentAsync(int studentId)
    {
        return await _context.Borrowings
            .AsNoTracking()
            .Where(b => b.StudentId == studentId && b.Status == BorrowingStatus.Active)
            .ToListAsync();
    }

    public async Task<int> CountActiveByStudentAsync(int studentId)
    {
        return await _context.Borrowings
            .CountAsync(b => b.StudentId == studentId && b.Status == BorrowingStatus.Active);
    }

    public async Task<List<ActiveBorrowingDetails>> GetActiveBorrowingDetailsAsync()
    {
        return await (
            from b in _context.Borrowings
            join s in _context.Students on b.StudentId equals s.Id
            join e in _context.Equipment on b.EquipmentId equals e.Id
            where b.Status == BorrowingStatus.Active
            orderby b.ReturnDate
            select new ActiveBorrowingDetails(b.Id, s.Name, e.Name, b.BorrowDate, b.ReturnDate)
        ).ToListAsync();
    }

    public async Task AddBorrowingAsync(Borrowing borrowing)
    {
        _context.Borrowings.Add(borrowing);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Borrowing borrowing)
    {
        _context.Borrowings.Update(borrowing);
        await _context.SaveChangesAsync();
    }
}