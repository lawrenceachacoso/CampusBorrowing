using CampusBorrowing.Domain;
using CampusBorrowing.Application.Models;
namespace CampusBorrowing.Application.Interfaces;
public interface IBorrowingRepository
{
    Task<int> CountActiveByStudentAsync(int studentId);
    Task<List<ActiveBorrowingDetails>> GetActiveBorrowingDetailsAsync();
    Task<Borrowing?> GetBorrowingAsync(int id);
    Task<List<Borrowing>> GetActiveBorrowingByStudentAsync(int studentId);
    Task AddBorrowingAsync(Borrowing borrowing);
    Task UpdateAsync(Borrowing borrowing);
    public Task UpdateAsync(Equipment equipment) => Task.CompletedTask;


}
