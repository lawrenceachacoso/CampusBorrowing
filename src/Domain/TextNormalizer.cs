namespace CampusBorrowing.Domain;

public static class TextNormalizer
{
    // Trims; blank becomes null (BR-06: blank optional text is stored as absent).
    public static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Comparison key: trimmed + case-insensitive (BR-01, BR-05, BR-16).
    public static string Key(string value) => value.Trim().ToUpperInvariant();
}