using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

public class ReturnEquipmentResult
{
    public bool Success { get; }
    public OperationStatus Status { get; }
    public string? FailureReason { get; }
    public Borrowing? Borrowing { get; }

    private ReturnEquipmentResult(bool success, OperationStatus status, string? failureReason, Borrowing? borrowing)
    {
        Success = success;
        Status = status;
        FailureReason = failureReason;
        Borrowing = borrowing;
    }

    public static ReturnEquipmentResult Succeeded(Borrowing borrowing) =>
        new(true, OperationStatus.Success, null, borrowing);

    public static ReturnEquipmentResult Failed(string reason, OperationStatus status = OperationStatus.Rejected) =>
        new(false, status, reason, null);
}
