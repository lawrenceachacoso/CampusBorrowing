using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Interfaces;

public interface IBorrowingRepository
{
    Task<List<ActiveBorrowingDetails>> GetActiveBorrowingDetailsAsync(CancellationToken ct = default);

    Task<List<BorrowingHistoryRow>> GetStudentHistoryAsync(int studentId, CancellationToken ct = default);
    Task<List<BorrowingHistoryRow>> GetEquipmentHistoryAsync(int equipmentId, CancellationToken ct = default);
    Task<List<BorrowingHistoryRow>> SearchAsync(string? text, BorrowingStatusFilter status,
        BorrowingSortField sortField, SortDirection direction, CancellationToken ct = default);

    // One transaction: revalidates at commit time, then creates every borrowing and
    // marks every item unavailable, or changes nothing (BR-15).
    Task<OperationResult<IReadOnlyList<Borrowing>>> CheckOutAsync(
        int studentId,
        IReadOnlyList<int> equipmentIds,
        DateOnly checkoutDate,
        DateOnly expectedReturnDate,
        CancellationToken ct = default);

    // One transaction: marks the borrowing returned and the item available (BR-13).
    Task<OperationResult<Borrowing>> ReturnAsync(
        int borrowingId,
        DateOnly returnedOn,
        CancellationToken ct = default);
}
