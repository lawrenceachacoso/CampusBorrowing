namespace CampusBorrowing.Domain;

public class Equipment
{
    public int Id { get; private set; }
    public string Identifier { get; private set; }
    public string IdentifierKey { get; private set; }
    public string Name { get; private set; }
    public string? Type { get; private set; }
    public string? Description { get; private set; }
    public bool Availability { get; private set; }

    public Equipment(int id, string name, string? type, bool availability = true,
                     string? identifier = null, string? description = null)
    {
        Id = id;
        // The fallback identifier only keeps the older in-memory/console code compiling.
        // Real registration (UC-15) always supplies an identifier.
        Identifier = (identifier ?? $"EQ-{id:D3}").Trim();
        IdentifierKey = TextNormalizer.Key(Identifier);
        Name = name.Trim();
        Type = TextNormalizer.CleanOptional(type);
        Description = TextNormalizer.CleanOptional(description);
        Availability = availability;
    }

    public void UpdateDetails(string identifier, string name, string? type, string? description)
    {
        Identifier = identifier.Trim();
        IdentifierKey = TextNormalizer.Key(identifier);
        Name = name.Trim();
        Type = TextNormalizer.CleanOptional(type);
        Description = TextNormalizer.CleanOptional(description);
    }

    public void Borrowed() => Availability = false;
    public void Available() => Availability = true;
}