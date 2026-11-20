using CampusBorrowing.Application.Interfaces;

namespace CampusBorrowing.Application.Services;

public class BorrowEquipmentService
{
    private readonly IBorrowingRepository _borrowingRepository;

    public BorrowEquipmentService(IBorrowingRepository borrowingRepository)
    {
        _borrowingRepository = borrowingRepository;
    }

    // UC-03: a single-item borrow uses the same atomic path as UC-06.
    public async Task<BorrowEquipmentResult> BorrowAsync(int studentId, int equipmentId, DateOnly expectedReturnDate)
    {
        var outcome = await _borrowingRepository.CheckOutAsync(
            studentId, new[] { equipmentId }, LocalDate.Today, expectedReturnDate);

        return outcome.Success
            ? BorrowEquipmentResult.Succeeded(outcome.Value![0])
            : BorrowEquipmentResult.Failed(
                outcome.Message ?? "The borrowing could not be completed.", outcome.Status);
    }
}
