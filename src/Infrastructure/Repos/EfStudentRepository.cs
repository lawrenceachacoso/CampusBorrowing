using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfStudentRepository : IStudentRepository
{
    private const string DuplicateNumberMessage =
        "A student with this student number already exists (case and surrounding spaces are ignored).";
    private const string NotFoundMessage =
        "That student no longer exists. Refresh the list and select again.";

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

    public async Task<List<Student>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Students.AsNoTracking().OrderBy(s => s.Name).ThenBy(s => s.Id).ToListAsync();
    }

    public Task<OperationResult<Student>> RegisterAsync(Student student) =>
        TransactionalWrite.RunAsync<Student>(_factory, async db =>
        {
            if (await db.Students.AnyAsync(s => s.StudentNumberKey == student.StudentNumberKey))
                return OperationResult<Student>.Fail(OperationStatus.Rejected, DuplicateNumberMessage);

            db.Students.Add(student);
            await db.SaveChangesAsync();
            return OperationResult<Student>.Ok(student);
        }, DescribeUniqueViolation);

    public Task<OperationResult<Student>> UpdateDetailsAsync(
        int id, string name, string studentNumber, string? contactInfo) =>
        TransactionalWrite.RunAsync<Student>(_factory, async db =>
        {
            var student = await db.Students.FirstOrDefaultAsync(s => s.Id == id);
            if (student is null)
                return OperationResult<Student>.Fail(OperationStatus.Rejected, NotFoundMessage);

            var key = TextNormalizer.Key(studentNumber);
            if (await db.Students.AnyAsync(s => s.Id != id && s.StudentNumberKey == key))
                return OperationResult<Student>.Fail(OperationStatus.Rejected, DuplicateNumberMessage);

            student.UpdateDetails(name, studentNumber, contactInfo);
            await db.SaveChangesAsync();
            return OperationResult<Student>.Ok(student);
        }, DescribeUniqueViolation);

    public Task<OperationResult<Student>> SetEligibilityAsync(int id, bool isAllowedToBorrow) =>
        TransactionalWrite.RunAsync<Student>(_factory, async db =>
        {
            var student = await db.Students.FirstOrDefaultAsync(s => s.Id == id);
            if (student is null)
                return OperationResult<Student>.Fail(OperationStatus.Rejected, NotFoundMessage);

            if (student.IsAllowedToBorrow == isAllowedToBorrow)
            {
                var note = isAllowedToBorrow
                    ? "This student is already permitted to borrow. No change was made."
                    : "This student is already restricted from borrowing. No change was made.";
                return OperationResult<Student>.Ok(student, note);
            }

            if (isAllowedToBorrow) student.Authorize();
            else student.Unauthorize();

            await db.SaveChangesAsync();
            return OperationResult<Student>.Ok(student);
        });

    private static string? DescribeUniqueViolation(string? constraintName) =>
        constraintName == "IX_Students_StudentNumberKey" ? DuplicateNumberMessage : null;
}
