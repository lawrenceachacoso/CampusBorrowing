using CampusBorrowing.Application.Models;
using CampusBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CampusBorrowing.Infrastructure.Repositories;

// Runs one unit of work in one short-lived context and one transaction, and turns every
// outcome into an OperationResult (BR-16, BR-18):
//   - the work returns a non-success result  -> nothing is committed (rolled back)
//   - a unique index is violated             -> a rejection (known constraint) or a conflict
//   - any other failure before commit        -> DatabaseError, nothing was saved
//   - a failure DURING commit                -> UnknownOutcome (never claim success or rollback)
internal static class TransactionalWrite
{
    public const string ConflictMessage =
        "The data changed while saving. Nothing was saved. Refresh and try again.";
    public const string DatabaseErrorMessage =
        "A database error occurred. Nothing was saved. Please try again.";
    public const string UnknownOutcomeMessage =
        "The connection was lost while saving, so it is not known whether the change was saved. " +
        "Do not retry yet: reconnect, refresh the lists, and check the result first.";

    public static async Task<OperationResult<T>> RunAsync<T>(
        IDbContextFactory<CampusBorrowingDbContext> factory,
        Func<CampusBorrowingDbContext, Task<OperationResult<T>>> work,
        Func<string?, string?>? describeUniqueViolation = null)
    {
        try
        {
            await using var db = await factory.CreateDbContextAsync();
            await using var tx = await db.Database.BeginTransactionAsync();

            var result = await work(db);
            if (!result.Success)
                return result;   // leaving the method disposes the transaction: rollback

            try
            {
                await tx.CommitAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return OperationResult<T>.Fail(OperationStatus.UnknownOutcome, UnknownOutcomeMessage);
            }

            return result;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                                           { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            var rejection = describeUniqueViolation?.Invoke(pg.ConstraintName);
            return rejection is not null
                ? OperationResult<T>.Fail(OperationStatus.Rejected, rejection)
                : OperationResult<T>.Fail(OperationStatus.Conflict, ConflictMessage);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OperationResult<T>.Fail(OperationStatus.DatabaseError, DatabaseErrorMessage);
        }
    }
}
