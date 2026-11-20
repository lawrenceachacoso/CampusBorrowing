using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

public class BorrowEquipmentResult
{
    public bool Success { get; }
    public OperationStatus Status { get; }
    public string? FailureReason { get; }
    public Borrowing? Borrowing { get; }

    private BorrowEquipmentResult(bool success, OperationStatus status, string? failureReason, Borrowing? borrowing)
    {
        Success = success;
        Status = status;
        FailureReason = failureReason;
        Borrowing = borrowing;
    }

    public static BorrowEquipmentResult Succeeded(Borrowing borrowing) =>
        new(true, OperationStatus.Success, null, borrowing);

    public static BorrowEquipmentResult Failed(string reason, OperationStatus status = OperationStatus.Rejected) =>
        new(false, status, reason, null);
}
