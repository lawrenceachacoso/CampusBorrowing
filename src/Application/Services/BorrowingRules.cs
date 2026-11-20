using CampusBorrowing.Domain;

namespace CampusBorrowing.Application.Services;

public static class BorrowingRules
{
    public const int MaxActiveBorrowings = 3;

    // Returns a rejection message, or null when the checkout is allowed (BR-08..BR-11).
    public static string? ValidateCheckout(
        Student? student,
        IReadOnlyList<Equipment?> items,
        int activeCount,
        DateOnly checkoutDate,
        DateOnly expectedReturnDate)
    {
        if (student is null)
            return "Student does not exist.";

        if (!student.IsAllowedToBorrow)
            return "Student is not currently allowed to borrow.";

        if (items.Any(i => i is null))
            return "One or more selected equipment items do not exist.";

        var unavailable = items.FirstOrDefault(i => !i!.Availability);
        if (unavailable is not null)
            return $"{unavailable.Name} is not available.";

        if (expectedReturnDate <= checkoutDate)
            return "Expected return date must be later than the checkout date.";

        if (activeCount + items.Count > MaxActiveBorrowings)
            return $"Student would exceed the limit of {MaxActiveBorrowings} active borrowings " +
                   $"(currently {activeCount}, requesting {items.Count}).";

        return null;
    }
}