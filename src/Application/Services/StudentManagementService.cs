using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

// UC-12 (register), UC-13 (update), UC-14 (eligibility) and the student list used by other screens.
public class StudentManagementService
{
    private const int MaxName = 100;
    private const int MaxNumber = 20;
    private const int MaxContact = 100;
    private const string LoadErrorMessage =
        "Could not load students from the database. Check that PostgreSQL is running, then press Refresh.";

    private readonly IStudentRepository _students;

    public StudentManagementService(IStudentRepository students)
    {
        _students = students;
    }

    public async Task<OperationResult<IReadOnlyList<Student>>> GetStudentsAsync()
    {
        try
        {
            var list = await _students.GetAllAsync();
            return OperationResult<IReadOnlyList<Student>>.Ok(list);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<Student>>.Fail(OperationStatus.DatabaseError, LoadErrorMessage);
        }
    }

    // BR-02: name and student number required, contact optional, new students are eligible.
    public async Task<OperationResult<Student>> RegisterAsync(string? name, string? studentNumber, string? contactInfo)
    {
        var error = Validate(name, studentNumber, contactInfo);
        if (error is not null)
            return OperationResult<Student>.Fail(OperationStatus.Rejected, error);

        return await _students.RegisterAsync(new Student(0, name!, studentNumber!, true, contactInfo));
    }

    // BR-03: same identity and history; a blank contact clears it.
    public async Task<OperationResult<Student>> UpdateAsync(int studentId, string? name, string? studentNumber, string? contactInfo)
    {
        var error = Validate(name, studentNumber, contactInfo);
        if (error is not null)
            return OperationResult<Student>.Fail(OperationStatus.Rejected, error);

        return await _students.UpdateDetailsAsync(studentId, name!, studentNumber!, contactInfo);
    }

    // BR-04: restricting never cancels or blocks the return of existing loans.
    public Task<OperationResult<Student>> SetEligibilityAsync(int studentId, bool isAllowedToBorrow) =>
        _students.SetEligibilityAsync(studentId, isAllowedToBorrow);

    private static string? Validate(string? name, string? studentNumber, string? contactInfo)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Full name is required.";
        if (string.IsNullOrWhiteSpace(studentNumber))
            return "Student number is required.";
        if (name.Trim().Length > MaxName)
            return $"Full name must be at most {MaxName} characters.";
        if (studentNumber.Trim().Length > MaxNumber)
            return $"Student number must be at most {MaxNumber} characters.";

        var contact = TextNormalizer.CleanOptional(contactInfo);
        if (contact is not null && contact.Length > MaxContact)
            return $"Contact information must be at most {MaxContact} characters.";

        return null;
    }
}
