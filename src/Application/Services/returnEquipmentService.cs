using CampusBorrowing.Application.Interfaces;

namespace CampusBorrowing.Application.Services;

public class ReturnEquipmentService
{
    private readonly IBorrowingRepository _borrowingRepository;

    public ReturnEquipmentService(IBorrowingRepository borrowingRepository)
    {
        _borrowingRepository = borrowingRepository;
    }

    public async Task<ReturnEquipmentResult> ReturnAsync(int borrowingId)
    {
        var outcome = await _borrowingRepository.ReturnAsync(borrowingId, LocalDate.Today);

        return outcome.Success
            ? ReturnEquipmentResult.Succeeded(outcome.Value!)
            : ReturnEquipmentResult.Failed(
                outcome.Message ?? "The return could not be completed.", outcome.Status);
    }
}
