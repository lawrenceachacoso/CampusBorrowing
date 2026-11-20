using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    // Inserts starter data only into an empty database; never touches existing rows.
    public static void Seed(CampusBorrowingDbContext db)
    {
        if (db.Students.Any() || db.Equipment.Any() || db.Borrowings.Any())
            return;

        var juan = new Student(0, "Juan Dela Cruz", "2023-0001");
        var maria = new Student(0, "Maria Santos", "2023-0002");
        var pedro = new Student(0, "Pedro Reyes", "2023-0003", isAllowedToBorrow: false);

        var multimeter = new Equipment(0, "Digital Multimeter", "Measurement", true, "EQ-001");
        var scope = new Equipment(0, "Oscilloscope", "Measurement", true, "EQ-002");
        var solder = new Equipment(0, "Soldering Iron", "Tools", true, "EQ-003");
        var generator = new Equipment(0, "Function Generator", "Measurement", false, "EQ-004");
        var laptop = new Equipment(0, "Laptop 01", "Computing", true, "EQ-005");

        db.Students.AddRange(juan, maria, pedro);
        db.Equipment.AddRange(multimeter, scope, solder, generator, laptop);
        db.SaveChanges();   // generates the real IDs

        db.Borrowings.Add(new Borrowing(0, maria.Id, generator.Id,
            LocalDate.Today.AddDays(-2), LocalDate.Today.AddDays(5)));
        db.SaveChanges();
    }
}