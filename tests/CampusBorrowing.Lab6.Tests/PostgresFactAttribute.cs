using Xunit;

namespace CampusBorrowing.Lab6.Tests;

/// <summary>PostgreSQL cases are explicitly skipped unless an admin connection is configured.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CAMPUSBORROWING_TEST_ADMIN")))
            Skip = "Set CAMPUSBORROWING_TEST_ADMIN to a local PostgreSQL admin connection for isolated Lab 6 tests.";
    }
}
