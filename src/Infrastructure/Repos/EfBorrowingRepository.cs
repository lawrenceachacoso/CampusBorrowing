using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CampusBorrowing.Infrastructure.Repositories;

public class EfBorrowingRepository : IBorrowingRepository
{
    private const string ConflictMessage =
        "The data changed while saving (for example, another user just borrowed one of these items). " +
        "Nothing was saved. Refresh and try again.";
    private const string DatabaseErrorMessage =
        "A database error occurred. Nothing was saved. Please try again.";
    private const string UnknownOutcomeMessage =
        "The connection was lost while saving, so it is not known whether the change was saved. " +
        "Do not retry yet: reconnect, refresh the lists, and check the result first.";

    private readonly IDbContextFactory<CampusBorrowingDbContext> _factory;

    public EfBorrowingRepository(IDbContextFactory<CampusBorrowingDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<List<ActiveBorrowingDetails>> GetActiveBorrowingDetailsAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await (
            from b in db.Borrowings.AsNoTracking()
            join s in db.Students on b.StudentId equals s.Id
            join e in db.Equipment on b.EquipmentId equals e.Id
            where b.Status == BorrowingStatus.Active
            orderby b.ReturnDate, b.Id
            select new ActiveBorrowingDetails(b.Id, s.Name, e.Name, b.BorrowDate, b.ReturnDate)
        ).ToListAsync(ct);
    }

    public Task<List<BorrowingHistoryRow>> GetStudentHistoryAsync(int studentId, CancellationToken ct = default) =>
        QueryHistoryAsync(studentId, null, null, BorrowingStatusFilter.All, BorrowingSortField.CheckoutDate, SortDirection.Descending, ct);

    public Task<List<BorrowingHistoryRow>> GetEquipmentHistoryAsync(int equipmentId, CancellationToken ct = default) =>
        QueryHistoryAsync(null, equipmentId, null, BorrowingStatusFilter.All, BorrowingSortField.CheckoutDate, SortDirection.Descending, ct);

    public Task<List<BorrowingHistoryRow>> SearchAsync(string? text, BorrowingStatusFilter status,
        BorrowingSortField sortField, SortDirection direction, CancellationToken ct = default) =>
        QueryHistoryAsync(null, null, text, status, sortField, direction, ct);

    private async Task<List<BorrowingHistoryRow>> QueryHistoryAsync(int? studentId, int? equipmentId, string? text,
        BorrowingStatusFilter status, BorrowingSortField sortField, SortDirection direction, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var query = from b in db.Borrowings.AsNoTracking()
                    join s in db.Students.AsNoTracking() on b.StudentId equals s.Id
                    join e in db.Equipment.AsNoTracking() on b.EquipmentId equals e.Id
                    select new { Borrowing = b, Student = s, Equipment = e };
        if (studentId.HasValue) query = query.Where(x => x.Student.Id == studentId.Value);
        if (equipmentId.HasValue) query = query.Where(x => x.Equipment.Id == equipmentId.Value);
        if (status == BorrowingStatusFilter.Active) query = query.Where(x => x.Borrowing.Status == BorrowingStatus.Active);
        if (status == BorrowingStatusFilter.Returned) query = query.Where(x => x.Borrowing.Status == BorrowingStatus.Returned);
        var term = text?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var pattern = $"%{term}%";
            query = query.Where(x => EF.Functions.ILike(x.Student.Name, pattern) ||
                                     EF.Functions.ILike(x.Student.StudentNumber, pattern) ||
                                     EF.Functions.ILike(x.Equipment.Name, pattern));
        }
        var ordered = sortField == BorrowingSortField.ExpectedReturnDate
            ? direction == SortDirection.Ascending
                ? query.OrderBy(x => x.Borrowing.ReturnDate).ThenBy(x => x.Borrowing.Id)
                : query.OrderByDescending(x => x.Borrowing.ReturnDate).ThenBy(x => x.Borrowing.Id)
            : direction == SortDirection.Ascending
                ? query.OrderBy(x => x.Borrowing.BorrowDate).ThenBy(x => x.Borrowing.Id)
                : query.OrderByDescending(x => x.Borrowing.BorrowDate).ThenBy(x => x.Borrowing.Id);
        return await ordered.Select(x => new BorrowingHistoryRow(
            x.Borrowing.Id, x.Student.Id, x.Student.Name, x.Student.StudentNumber,
            x.Equipment.Id, x.Equipment.Name, x.Equipment.Identifier,
            x.Borrowing.BorrowDate, x.Borrowing.ReturnDate, x.Borrowing.Status, x.Borrowing.ReturnedAt))
            .ToListAsync(ct);
    }

    public async Task<OperationResult<IReadOnlyList<Borrowing>>> CheckOutAsync(
        int studentId,
        IReadOnlyList<int> equipmentIds,
        DateOnly checkoutDate,
        DateOnly expectedReturnDate,
        CancellationToken ct = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Lock the student row first: two checkouts by the same student queue up here,
            // so the active-item limit cannot be beaten by concurrent requests.
            var students = await db.Students
                .FromSql($"SELECT * FROM \"Students\" WHERE \"Id\" = {studentId} FOR UPDATE")
                .ToListAsync(ct);
            var student = students.FirstOrDefault();

            // Lock the item rows in a fixed order (by Id) so two checkouts cannot deadlock.
            var ids = equipmentIds.ToArray();
            var lockedEquipment = await db.Equipment
                .FromSql($"SELECT * FROM \"Equipment\" WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR UPDATE")
                .ToListAsync(ct);
            var items = equipmentIds
                .Select(id => lockedEquipment.FirstOrDefault(e => e.Id == id))
                .ToList();

            var activeCount = await db.Borrowings.CountAsync(
                b => b.StudentId == studentId && b.Status == BorrowingStatus.Active, ct);

            // Revalidate on fresh, locked data at the transaction boundary (BR-15).
            var rejection = BorrowingRules.ValidateCheckout(
                student, items, activeCount, checkoutDate, expectedReturnDate);
            if (rejection is not null)
                return OperationResult<IReadOnlyList<Borrowing>>.Fail(OperationStatus.Rejected, rejection);

            var created = new List<Borrowing>();
            foreach (var item in items)
            {
                item!.Borrowed();
                created.Add(new Borrowing(0, studentId, item.Id, checkoutDate, expectedReturnDate));
            }
            db.Borrowings.AddRange(created);
            await db.SaveChangesAsync(ct);

            try
            {
                await tx.CommitAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return OperationResult<IReadOnlyList<Borrowing>>.Fail(
                    OperationStatus.UnknownOutcome, UnknownOutcomeMessage);
            }

            return OperationResult<IReadOnlyList<Borrowing>>.Ok(created);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // The partial unique index stopped a duplicate active borrowing.
            return OperationResult<IReadOnlyList<Borrowing>>.Fail(OperationStatus.Conflict, ConflictMessage);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<Borrowing>>.Fail(OperationStatus.DatabaseError, DatabaseErrorMessage);
        }
    }

    public async Task<OperationResult<Borrowing>> ReturnAsync(
        int borrowingId,
        DateOnly returnedOn,
        CancellationToken ct = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var rows = await db.Borrowings
                .FromSql($"SELECT * FROM \"Borrowings\" WHERE \"Id\" = {borrowingId} FOR UPDATE")
                .ToListAsync(ct);
            var borrowing = rows.FirstOrDefault();

            if (borrowing is null)
                return OperationResult<Borrowing>.Fail(OperationStatus.Rejected, "Borrowing record not found.");

            if (borrowing.Status == BorrowingStatus.Returned)
                return OperationResult<Borrowing>.Fail(OperationStatus.Rejected, "This borrowing has already been returned.");

            if (returnedOn < borrowing.BorrowDate)
                return OperationResult<Borrowing>.Fail(OperationStatus.Rejected, "The return date cannot be earlier than the checkout date.");

            var equipment = await db.Equipment.FirstOrDefaultAsync(e => e.Id == borrowing.EquipmentId, ct);
            if (equipment is null)
                return OperationResult<Borrowing>.Fail(OperationStatus.Rejected, "Associated equipment could not be found.");

            borrowing.Return(returnedOn);
            equipment.Available();
            await db.SaveChangesAsync(ct);

            try
            {
                await tx.CommitAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return OperationResult<Borrowing>.Fail(OperationStatus.UnknownOutcome, UnknownOutcomeMessage);
            }

            return OperationResult<Borrowing>.Ok(borrowing);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return OperationResult<Borrowing>.Fail(OperationStatus.Conflict, ConflictMessage);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<Borrowing>.Fail(OperationStatus.DatabaseError, DatabaseErrorMessage);
        }
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
