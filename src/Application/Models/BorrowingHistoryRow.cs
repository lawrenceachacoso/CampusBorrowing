using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Models;

public sealed record BorrowingHistoryRow(
    int BorrowingId,
    int StudentId,
    string StudentName,
    string StudentNumber,
    int EquipmentId,
    string EquipmentName,
    string EquipmentIdentifier,
    DateOnly BorrowDate,
    DateOnly ExpectedReturnDate,
    BorrowingStatus Status,
    DateOnly? ReturnedAt);

public enum BorrowingStatusFilter { All, Active, Returned }
public enum BorrowingSortField { CheckoutDate, ExpectedReturnDate }
public enum SortDirection { Ascending, Descending }
