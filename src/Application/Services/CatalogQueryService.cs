using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

// Read-only queries for the screens (UC-01, UC-02, UC-04). The ViewModel talks to this
// service instead of to repositories, and a database failure is reported as an error
// result, so "no data" and "could not load" are never confused (BR-19).
public class CatalogQueryService
{
    private const string LoadErrorMessage =
        "Could not load data from the database. Check that PostgreSQL is running, then press Refresh.";

    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IBorrowingRepository _borrowingRepository;

    public CatalogQueryService(
        IEquipmentRepository equipmentRepository,
        IBorrowingRepository borrowingRepository)
    {
        _equipmentRepository = equipmentRepository;
        _borrowingRepository = borrowingRepository;
    }

    public async Task<OperationResult<IReadOnlyList<Equipment>>> GetEquipmentAsync(bool availableOnly)
    {
        try
        {
            var items = availableOnly
                ? await _equipmentRepository.GetAvailableAsync()
                : await _equipmentRepository.GetAllAsync();
            return OperationResult<IReadOnlyList<Equipment>>.Ok(items);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<Equipment>>.Fail(OperationStatus.DatabaseError, LoadErrorMessage);
        }
    }

    public async Task<OperationResult<IReadOnlyList<ActiveBorrowingDetails>>> GetActiveBorrowingsAsync()
    {
        try
        {
            var items = await _borrowingRepository.GetActiveBorrowingDetailsAsync();
            return OperationResult<IReadOnlyList<ActiveBorrowingDetails>>.Ok(items);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<ActiveBorrowingDetails>>.Fail(OperationStatus.DatabaseError, LoadErrorMessage);
        }
    }
}
