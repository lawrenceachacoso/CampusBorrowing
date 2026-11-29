using CampusBorrowing.Application.Interfaces;

namespace CampusBorrowing.Application.Services;

public class BorrowEquipmentService
{
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IBusinessClock _clock;

    public BorrowEquipmentService(IBorrowingRepository borrowingRepository, IBusinessClock clock)
    {
        _borrowingRepository = borrowingRepository;
        _clock = clock;
    }

    // UC-03: a single-item borrow uses the same atomic path as UC-06.
    public async Task<BorrowEquipmentResult> BorrowAsync(int studentId, int equipmentId, DateOnly expectedReturnDate)
    {
        var outcome = await _borrowingRepository.CheckOutAsync(
            studentId, new[] { equipmentId }, _clock.Today, expectedReturnDate);

        return outcome.Success
            ? BorrowEquipmentResult.Succeeded(outcome.Value![0])
            : BorrowEquipmentResult.Failed(
                outcome.Message ?? "The borrowing could not be completed.", outcome.Status);
    }
}
