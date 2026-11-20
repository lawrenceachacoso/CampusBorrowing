namespace CampusBorrowing.Application.Models;

public record ActiveBorrowingDetails(
    int BorrowingId,
    string StudentName,
    string EquipmentName,
    DateOnly BorrowDate,
    DateOnly ExpectedReturnDate);