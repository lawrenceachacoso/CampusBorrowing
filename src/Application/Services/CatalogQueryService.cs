using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;
using System.Net.Http;

namespace CampusBorrowing.Application.Services;

// Read-only queries for the screens (UC-01, UC-02, UC-04). The ViewModel talks to this
// service instead of to repositories, and a database failure is reported as an error
// result, so "no data" and "could not load" are never confused (BR-19).
public class CatalogQueryService
{
    private const string LoadErrorMessage =
        "Could not load data from the database. Check that PostgreSQL is running, then press Refresh.";

    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IBorrowingRepository _borrowingRepository;

    public CatalogQueryService(
        IEquipmentRepository equipmentRepository,
        IBorrowingRepository borrowingRepository,
        IStudentRepository studentRepository)
    {
        _equipmentRepository = equipmentRepository;
        _borrowingRepository = borrowingRepository;
        _studentRepository = studentRepository;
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
            return OperationResult<IReadOnlyList<Equipment>>.Fail(OperationStatus.DatabaseError, ErrorMessage(ex));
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
            return OperationResult<IReadOnlyList<ActiveBorrowingDetails>>.Fail(OperationStatus.DatabaseError, ErrorMessage(ex));
        }
    }

    public Task<OperationResult<IReadOnlyList<BorrowingHistoryRow>>> GetStudentHistoryAsync(int id) =>
        LoadHistoryAsync(async () =>
        {
            if (await _studentRepository.GetStudentByIdAsync(id) is null)
                throw new MissingHistorySubjectException("That student no longer exists. Refresh the choices and select again.");
            return await _borrowingRepository.GetStudentHistoryAsync(id);
        });

    public Task<OperationResult<IReadOnlyList<BorrowingHistoryRow>>> GetEquipmentHistoryAsync(int id) =>
        LoadHistoryAsync(async () =>
        {
            if (await _equipmentRepository.GetEquipmentAsync(id) is null)
                throw new MissingHistorySubjectException("That equipment record no longer exists. Refresh the choices and select again.");
            return await _borrowingRepository.GetEquipmentHistoryAsync(id);
        });

    public Task<OperationResult<IReadOnlyList<BorrowingHistoryRow>>> SearchBorrowingsAsync(
        string? text, BorrowingStatusFilter status, BorrowingSortField sortField, SortDirection direction) =>
        LoadHistoryAsync(() => _borrowingRepository.SearchAsync(text, status, sortField, direction));

    private static async Task<OperationResult<IReadOnlyList<BorrowingHistoryRow>>> LoadHistoryAsync(
        Func<Task<List<BorrowingHistoryRow>>> load)
    {
        try
        {
            return OperationResult<IReadOnlyList<BorrowingHistoryRow>>.Ok(await load());
        }
        catch (MissingHistorySubjectException ex)
        {
            return OperationResult<IReadOnlyList<BorrowingHistoryRow>>.Fail(OperationStatus.Rejected, ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<BorrowingHistoryRow>>.Fail(
                OperationStatus.DatabaseError, ErrorMessage(ex));
        }
    }

    private static string ErrorMessage(Exception ex) => ex is HttpRequestException { StatusCode: null }
        ? "Cannot reach the Campus Borrowing API. Check that it is running, then refresh."
        : ex is HttpRequestException { StatusCode: { } code }
            ? $"The API returned HTTP {(int)code}. The request could not be completed; refresh and try again."
            : LoadErrorMessage;

    private sealed class MissingHistorySubjectException(string message) : Exception(message);
}
