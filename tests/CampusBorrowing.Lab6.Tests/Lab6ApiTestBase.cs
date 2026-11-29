using System.Net;
using System.Net.Http.Json;
using CampusBorrowing.Api;
using CampusBorrowing.Application.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace CampusBorrowing.Lab6.Tests;

public abstract class Lab6ApiTestBase : IAsyncLifetime
{
    protected const int S1 = 1, S2 = 2, S3 = 3, S4 = 4;
    protected const int E1 = 1, E2 = 2, E3 = 3, E4 = 4, E5 = 5, E6 = 6, E7 = 7;
    protected static readonly DateOnly D = FixedBusinessClock.D;
    private WebApplicationFactory<Program>? _factory;
    private string? _adminConnectionString;
    private string? _testDatabaseName;
    private string? _testConnectionString;
    private string? _previousConnectionOverride;

    protected HttpClient Client { get; private set; } = null!;
    protected string TestConnectionString => _testConnectionString!;

    public async Task InitializeAsync()
    {
        _adminConnectionString = Environment.GetEnvironmentVariable("CAMPUSBORROWING_TEST_ADMIN");
        if (string.IsNullOrWhiteSpace(_adminConnectionString))
            throw new InvalidOperationException("CAMPUSBORROWING_TEST_ADMIN is required for a PostgreSQL test.");

        var admin = new NpgsqlConnectionStringBuilder(_adminConnectionString) { Database = "postgres", Pooling = false };
        if (!IsLocalHost(admin.Host ?? string.Empty))
            throw new InvalidOperationException("Lab 6 tests only create disposable databases on localhost; refusing a remote PostgreSQL host.");

        _testDatabaseName = $"campus_borrowing_lab6_test_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(admin.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{_testDatabaseName}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        var testBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = _testDatabaseName,
            Pooling = false,
            Timeout = 10,
            CommandTimeout = 30
        };
        _testConnectionString = testBuilder.ConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:CampusBorrowing"] = _testConnectionString }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IBusinessClock>();
                services.AddSingleton<IBusinessClock, FixedBusinessClock>();
            });
        });
        // Program reads this explicit override after user-secrets so a developer's
        // application database can never win over the disposable test database.
        _previousConnectionOverride = Environment.GetEnvironmentVariable("CAMPUSBORROWING_CONNECTION_STRING");
        Environment.SetEnvironmentVariable("CAMPUSBORROWING_CONNECTION_STRING", _testConnectionString);
        try
        {
            Client = _factory.CreateClient(); // API applies migrations before the fixture is loaded.
        }
        finally
        {
            Environment.SetEnvironmentVariable("CAMPUSBORROWING_CONNECTION_STRING", _previousConnectionOverride);
        }
        await ResetFixtureAsync();
    }

    public async Task DisposeAsync()
    {
        Environment.SetEnvironmentVariable("CAMPUSBORROWING_CONNECTION_STRING", _previousConnectionOverride);
        Client?.Dispose();
        _factory?.Dispose();
        if (_testDatabaseName is null || _adminConnectionString is null) return;

        NpgsqlConnection.ClearAllPools();
        var admin = new NpgsqlConnectionStringBuilder(_adminConnectionString) { Database = "postgres", Pooling = false };
        await using var connection = new NpgsqlConnection(admin.ConnectionString);
        await connection.OpenAsync();
        await using (var terminate = new NpgsqlCommand(
            "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = @database AND pid <> pg_backend_pid()",
            connection))
        {
            terminate.Parameters.AddWithValue("database", _testDatabaseName);
            await terminate.ExecuteNonQueryAsync();
        }
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_testDatabaseName}\"", connection);
        await drop.ExecuteNonQueryAsync();
    }

    protected async Task ResetFixtureAsync(bool includeBorrowings = true)
    {
        await using var connection = new NpgsqlConnection(TestConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            DROP TRIGGER IF EXISTS lab6_fail_second_borrowing ON "Borrowings";
            DROP FUNCTION IF EXISTS lab6_fail_second_borrowing_fn();
            TRUNCATE TABLE "Borrowings", "Equipment", "Students" RESTART IDENTITY CASCADE;
            INSERT INTO "Students" ("Id", "Name", "StudentNumber", "StudentNumberKey", "ContactInfo", "IsAllowedToBorrow") VALUES
                (1, 'Ada', 'ST-100', 'ST-100', NULL, TRUE),
                (2, 'Ben', 'ST-200', 'ST-200', NULL, FALSE),
                (3, 'Cara', 'ST-300', 'ST-300', NULL, TRUE),
                (4, 'Dani', 'ST-400', 'ST-400', NULL, TRUE);
            INSERT INTO "Equipment" ("Id", "Identifier", "IdentifierKey", "Name", "Type", "Description", "Availability") VALUES
                (1, 'EQ-001', 'EQ-001', 'Camera', 'Media', NULL, FALSE),
                (2, 'EQ-002', 'EQ-002', 'Laptop', 'Computing', NULL, TRUE),
                (3, 'EQ-003', 'EQ-003', 'Projector', 'Media', NULL, TRUE),
                (4, 'EQ-004', 'EQ-004', 'Tablet', 'Computing', NULL, FALSE),
                (5, 'EQ-005', 'EQ-005', 'Microphone', 'Audio', NULL, FALSE),
                (6, 'EQ-006', 'EQ-006', 'Tripod', 'Media', NULL, TRUE),
                (7, 'EQ-007', 'EQ-007', 'Speaker', 'Audio', NULL, TRUE);
            """, connection);
        await command.ExecuteNonQueryAsync();

        if (includeBorrowings)
        {
            await using var borrowing = new NpgsqlCommand("""
                INSERT INTO "Borrowings" ("Id", "StudentId", "EquipmentId", "BorrowDate", "ExpectedReturnDate", "ReturnedAt", "Status") VALUES
                    (1, 1, 1, @d_minus_9, @d_minus_1, NULL, 'Active'),
                    (2, 1, 3, @d_minus_8, @d_plus_2, @d_minus_2, 'Returned'),
                    (3, 3, 4, @d_minus_7, @d_plus_2, NULL, 'Active'),
                    (4, 3, 5, @d_minus_7, @d_plus_2, NULL, 'Active');
                """, connection);
            borrowing.Parameters.AddWithValue("d_minus_9", D.AddDays(-9));
            borrowing.Parameters.AddWithValue("d_minus_1", D.AddDays(-1));
            borrowing.Parameters.AddWithValue("d_minus_8", D.AddDays(-8));
            borrowing.Parameters.AddWithValue("d_plus_2", D.AddDays(2));
            borrowing.Parameters.AddWithValue("d_minus_2", D.AddDays(-2));
            borrowing.Parameters.AddWithValue("d_minus_7", D.AddDays(-7));
            await borrowing.ExecuteNonQueryAsync();
        }

        await using var sequences = new NpgsqlCommand("""
            SELECT setval(pg_get_serial_sequence('"Students"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Students"), 1), true);
            SELECT setval(pg_get_serial_sequence('"Equipment"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Equipment"), 1), true);
            SELECT setval(pg_get_serial_sequence('"Borrowings"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Borrowings"), 1), true);
            """, connection);
        await sequences.ExecuteNonQueryAsync();
    }

    protected async Task<T> GetJsonAsync<T>(string uri)
    {
        using var response = await Client.GetAsync(uri);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    protected async Task<int> ScalarIntAsync(string sql, params NpgsqlParameter[] parameters)
    {
        await using var connection = new NpgsqlConnection(TestConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    protected static bool IsSuccess(HttpStatusCode status) => (int)status is >= 200 and < 300;

    private static bool IsLocalHost(string host) => host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
        || host.Equals("::1", StringComparison.OrdinalIgnoreCase);
}
