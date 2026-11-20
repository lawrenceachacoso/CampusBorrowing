namespace CampusBorrowing.Application.Models;

public enum OperationStatus
{
    Success,
    Rejected,        // a business rule was broken; nothing changed
    Conflict,        // data changed underneath us; nothing changed
    DatabaseError,   // known failure; nothing changed
    UnknownOutcome   // connection lost during commit; result must be checked after reconnecting
}

public sealed class OperationResult<T>
{
    public OperationStatus Status { get; }
    public string? Message { get; }
    public T? Value { get; }
    public bool Success => Status == OperationStatus.Success;

    private OperationResult(OperationStatus status, string? message, T? value)
    {
        Status = status;
        Message = message;
        Value = value;
    }

    public static OperationResult<T> Ok(T value) => new(OperationStatus.Success, null, value);

    public static OperationResult<T> Fail(OperationStatus status, string message) => new(status, message, default);
}