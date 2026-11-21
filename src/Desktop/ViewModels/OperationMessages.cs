using CampusBorrowing.Application.Models;

namespace CampusBorrowing.Desktop.ViewModels;

// Shared wording rules (BR-15, BR-18): a rejection explains itself; conflicts, database errors
// and unknown outcomes use the service's own message, which never claims success or failure
// when that is not known.
internal static class OperationMessages
{
    public const string RefreshFailedNote =
        " The lists could not be refreshed; check the database connection.";

    public static string ForFailure(OperationStatus status, string? reason, string action) =>
        status == OperationStatus.Rejected
            ? $"Could not {action}: {reason}"
            : reason ?? $"The {action} could not be completed.";

    // After a conflict or an unknown outcome, staff must decide from fresh data.
    public static bool NeedsRefresh(OperationStatus status) =>
        status is OperationStatus.Conflict or OperationStatus.UnknownOutcome;
}
