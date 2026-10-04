namespace CampusBorrowing.Infrastructure.Persistence;

public static class DatabasePaths
{
    public static string GetDatabasePath()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CampusBorrowing");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "campusborrowing.db");
    }
}
