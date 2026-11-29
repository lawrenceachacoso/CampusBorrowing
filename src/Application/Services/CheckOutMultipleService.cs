using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

public class CheckOutMultipleService
{
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IBusinessClock _clock;

    public CheckOutMultipleService(IBorrowingRepository borrowingRepository, IBusinessClock clock)
    {
        _borrowingRepository = borrowingRepository;
        _clock = clock;
    }

    public async Task<OperationResult<IReadOnlyList<Borrowing>>> CheckOutAsync(
        int studentId,
        IReadOnlyList<int> equipmentIds,
        DateOnly expectedReturnDate,
        CancellationToken ct = default)
    {
        // BR-12: at least two distinct items; reject duplicates rather than silently merging them.
        if (equipmentIds.Count < 2)
            return OperationResult<IReadOnlyList<Borrowing>>.Fail(
                OperationStatus.Rejected, "Select at least two items for a multi-item checkout.");

        if (equipmentIds.Distinct().Count() != equipmentIds.Count)
            return OperationResult<IReadOnlyList<Borrowing>>.Fail(
                OperationStatus.Rejected, "The same item was selected more than once.");

        return await _borrowingRepository.CheckOutAsync(
            studentId, equipmentIds, _clock.Today, expectedReturnDate, ct);
    }
}
