using CampusBorrowing.Application.Services;

namespace CampusBorrowing.Lab6.Tests;

public sealed class FixedBusinessClock : IBusinessClock
{
    public static readonly DateOnly D = new(2030, 1, 15);
    public DateOnly Today => D;
}
