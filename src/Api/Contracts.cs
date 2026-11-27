using CampusBorrowing.Domain;
using CampusBorrowing.Application.Models;

namespace CampusBorrowing.Api;

public sealed record StudentDto(int Id, string StudentNumber, string FullName, string? Contact, bool IsEligible);
public sealed record EquipmentDto(int Id, string EquipmentCode, string Name, string? Description, bool IsAvailable);
public sealed record BorrowingDto(int Id, int StudentId, int EquipmentId, DateOnly BorrowedDate,
    DateOnly ExpectedReturnDate, DateOnly? ReturnedDate, string Status,
    string StudentName, string StudentNumber, string EquipmentName, string EquipmentCode);
public sealed record CreateStudentRequest(string? StudentNumber, string? FullName, string? Contact);
public sealed record UpdateStudentRequest(string? StudentNumber, string? FullName, string? Contact);
public sealed record EligibilityRequest(bool IsEligible);
public sealed record CreateEquipmentRequest(string? EquipmentCode, string? Name, string? Description);
public sealed record UpdateEquipmentRequest(string? EquipmentCode, string? Name, string? Description);
public sealed record BorrowRequest(int StudentId, int EquipmentId, DateOnly ExpectedReturnDate);
public sealed record CheckoutRequest(int StudentId, IReadOnlyList<int>? EquipmentIds, DateOnly ExpectedReturnDate);
public sealed record ApiError(string Code, string Message);

internal static class ContractMapping
{
    public static StudentDto ToDto(Student s) => new(s.Id, s.StudentNumber, s.Name, s.ContactInfo, s.IsAllowedToBorrow);
    public static EquipmentDto ToDto(Equipment e) => new(e.Id, e.Identifier, e.Name, e.Description ?? e.Type, e.Availability);
    public static BorrowingDto ToDto(BorrowingHistoryRow b) => new(b.BorrowingId, b.StudentId, b.EquipmentId,
        b.BorrowDate, b.ExpectedReturnDate, b.ReturnedAt, b.Status.ToString(), b.StudentName, b.StudentNumber,
        b.EquipmentName, b.EquipmentIdentifier);
}
