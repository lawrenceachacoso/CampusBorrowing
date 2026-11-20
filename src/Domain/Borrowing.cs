namespace CampusBorrowing.Domain;

public class Borrowing
{
    public int Id { get; private set; }
    public int StudentId { get; private set; }
    public int EquipmentId { get; private set; }
    public DateOnly BorrowDate { get; private set; }
    public DateOnly ReturnDate { get; private set; }      // expected return date
    public DateOnly? ReturnedAt { get; private set; }     // actual return date
    public BorrowingStatus Status { get; private set; }

    public Borrowing(int id, int studentId, int equipmentId, DateOnly borrowDate, DateOnly returnDate)
    {
        Id = id;
        StudentId = studentId;
        EquipmentId = equipmentId;
        BorrowDate = borrowDate;
        ReturnDate = returnDate;
        Status = BorrowingStatus.Active;
    }

    public void Return(DateOnly returnedOn)
    {
        Status = BorrowingStatus.Returned;
        ReturnedAt = returnedOn;
    }
}