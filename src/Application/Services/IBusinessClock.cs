namespace CampusBorrowing.Application.Services;

/// <summary>Supplies local calendar dates for borrowing and return operations.</summary>
public interface IBusinessClock
{
    DateOnly Today { get; }
}

public sealed class LocalBusinessClock : IBusinessClock
{
    public DateOnly Today => LocalDate.Today;
}
