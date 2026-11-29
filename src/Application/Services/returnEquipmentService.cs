using CampusBorrowing.Application.Interfaces;

namespace CampusBorrowing.Application.Services;

public class ReturnEquipmentService
{
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IBusinessClock _clock;

    public ReturnEquipmentService(IBorrowingRepository borrowingRepository, IBusinessClock clock)
    {
        _borrowingRepository = borrowingRepository;
        _clock = clock;
    }

    public async Task<ReturnEquipmentResult> ReturnAsync(int borrowingId)
    {
        var outcome = await _borrowingRepository.ReturnAsync(borrowingId, _clock.Today);

        return outcome.Success
            ? ReturnEquipmentResult.Succeeded(outcome.Value!)
            : ReturnEquipmentResult.Failed(
                outcome.Message ?? "The return could not be completed.", outcome.Status);
    }
}
