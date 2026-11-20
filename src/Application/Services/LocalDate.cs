namespace CampusBorrowing.Application.Services;

// Documented convention (BR-11, BR-13): all borrowing dates are LOCAL calendar dates
// of the machine running the app, stored as PostgreSQL "date" columns.
public static class LocalDate
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}