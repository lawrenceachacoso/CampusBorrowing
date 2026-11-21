using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Interfaces;

public interface IStudentRepository
{
    Task<Student?> GetStudentByIdAsync(int id);
    Task<List<Student>> GetAllAsync();

    // Each write below is one transaction (BR-16, BR-18). Uniqueness is checked and also
    // enforced by PostgreSQL, so a race between two registrations cannot create a duplicate.
    Task<OperationResult<Student>> RegisterAsync(Student student);

    Task<OperationResult<Student>> UpdateDetailsAsync(int id, string name, string studentNumber, string? contactInfo);

    // Repeating the current choice changes nothing and returns a success with an explanatory message (BR-04).
    Task<OperationResult<Student>> SetEligibilityAsync(int id, bool isAllowedToBorrow);
}
