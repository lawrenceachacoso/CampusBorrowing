using CampusBorrowing.Domain;
using CampusBorrowing.Application.Interfaces;

namespace CampusBorrowing.Infrastructure.Repositories;

public class InMemoryEquipmentRepository : IEquipmentRepository
{
    private readonly List<Equipment> _equipment = new()
    {
        new Equipment(1, "Digital Multimeter", "Measurement"),
        new Equipment(2, "Oscilloscope", "Measurement"),
        new Equipment(3, "Soldering Iron", "Tools"),
        new Equipment(4, "Function Generator", "Measurement")

    };

    public Task<Equipment?> GetEquipmentAsync(int id)
    {
        var equipment = _equipment.FirstOrDefault(e => e.Id == id);
        return Task.FromResult(equipment);
    }

    public Task<List<Equipment>> GetAllAsync()
    {
        return Task.FromResult(_equipment);
    }

    public Task<List<Equipment>> GetAvailableAsync()
        => Task.FromResult(_equipment.Where(e => e.Availability).ToList());

    public Task UpdateAsync(Equipment equipment) => Task.CompletedTask;
}
