using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Interfaces;

public interface IEquipmentRepository
{
    Task<Equipment?> GetEquipmentAsync(int id);
    Task<List<Equipment>> GetAllAsync();
    Task<List<Equipment>> GetAvailableAsync();

    // New equipment is available with no active borrowing (BR-06).
    Task<OperationResult<Equipment>> RegisterAsync(Equipment equipment);

    // Descriptive fields only. Availability and borrowing state are never touched here (BR-07).
    Task<OperationResult<Equipment>> UpdateDetailsAsync(
        int id, string identifier, string name, string? type, string? description);
}
