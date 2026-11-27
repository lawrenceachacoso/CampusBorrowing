using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

// UC-15 (register equipment) and UC-16 (update descriptive details).
public class EquipmentManagementService
{
    private const int MaxIdentifier = 50;
    private const int MaxName = 100;
    private const int MaxType = 50;
    private const int MaxDescription = 500;

    private readonly IEquipmentRepository _equipment;

    public EquipmentManagementService(IEquipmentRepository equipment)
    {
        _equipment = equipment;
    }

    public async Task<OperationResult<IReadOnlyList<Equipment>>> GetAllAsync()
    {
        try { return OperationResult<IReadOnlyList<Equipment>>.Ok(await _equipment.GetAllAsync()); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<IReadOnlyList<Equipment>>.Fail(OperationStatus.DatabaseError,
                "Could not load equipment from the database. Check that PostgreSQL is running, then press Refresh.");
        }
    }

    // BR-06: identifier and name required; type/description optional; the item starts available.
    public async Task<OperationResult<Equipment>> RegisterAsync(
        string? identifier, string? name, string? type, string? description)
    {
        var error = Validate(identifier, name, type, description);
        if (error is not null)
            return OperationResult<Equipment>.Fail(OperationStatus.Rejected, error);

        return await _equipment.RegisterAsync(new Equipment(0, name!, type, true, identifier, description));
    }

    // BR-07: identifier, name, type and description only. Availability is not a parameter on purpose.
    public async Task<OperationResult<Equipment>> UpdateAsync(
        int equipmentId, string? identifier, string? name, string? type, string? description)
    {
        var error = Validate(identifier, name, type, description);
        if (error is not null)
            return OperationResult<Equipment>.Fail(OperationStatus.Rejected, error);

        return await _equipment.UpdateDetailsAsync(equipmentId, identifier!, name!, type, description);
    }

    private static string? Validate(string? identifier, string? name, string? type, string? description)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return "Equipment identifier is required.";
        if (string.IsNullOrWhiteSpace(name))
            return "Equipment name is required.";
        if (identifier.Trim().Length > MaxIdentifier)
            return $"Identifier must be at most {MaxIdentifier} characters.";
        if (name.Trim().Length > MaxName)
            return $"Name must be at most {MaxName} characters.";

        var cleanType = TextNormalizer.CleanOptional(type);
        if (cleanType is not null && cleanType.Length > MaxType)
            return $"Type must be at most {MaxType} characters.";

        var cleanDescription = TextNormalizer.CleanOptional(description);
        if (cleanDescription is not null && cleanDescription.Length > MaxDescription)
            return $"Description must be at most {MaxDescription} characters.";

        return null;
    }
}
