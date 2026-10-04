namespace CampusBorrowing.Application.Models;

public record ActiveBorrowingDetails(
    int BorrowingId,
    string StudentName,
    string EquipmentName,
    DateTime BorrowDate,
    DateTime ExpectedReturnDate);
    