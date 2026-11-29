using System.Net;
using System.Net.Http.Json;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Desktop.Services;
using Xunit;

namespace CampusBorrowing.Lab6.Tests;

public sealed class DesktopTransportTests
{
    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Requests { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(respond(request));
        }
    }

    [Fact]
    public async Task TC6_E07a_unreachable_transport_has_no_http_status_and_is_not_retried()
    {
        var requests = 0;
        using var http = new HttpClient(new ThrowingHandler(() => requests++)) { BaseAddress = new Uri("http://localhost/") };
        var adapter = new ApiRepositories(http);
        var result = await adapter.CheckOutAsync(4, new[] { 2 }, FixedBusinessClock.D, FixedBusinessClock.D.AddDays(2));
        Assert.False(result.Success);
        Assert.Equal(OperationStatus.DatabaseError, result.Status);
        Assert.Contains("Cannot reach", result.Message);
        Assert.Equal(1, requests);
    }

    [Fact]
    public async Task TC6_E07b_reachable_server_error_is_reported_as_an_http_failure_once()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new { code = "server_error", message = "The server could not complete the request." })
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var adapter = new ApiRepositories(http);
        var result = await adapter.CheckOutAsync(4, new[] { 2 }, FixedBusinessClock.D, FixedBusinessClock.D.AddDays(2));
        Assert.False(result.Success);
        Assert.Equal(OperationStatus.DatabaseError, result.Status);
        Assert.Equal("The server could not complete the request.", result.Message);
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task TC6_E07c_unknown_commit_acknowledgement_is_preserved_without_retry()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = JsonContent.Create(new { code = "outcome_unknown", message = "Do not retry yet: check the result after reconnecting." })
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var adapter = new ApiRepositories(http);
        var result = await adapter.CheckOutAsync(4, new[] { 2 }, FixedBusinessClock.D, FixedBusinessClock.D.AddDays(2));
        Assert.False(result.Success);
        Assert.Equal(OperationStatus.UnknownOutcome, result.Status);
        Assert.Contains("Do not retry", result.Message);
        Assert.Equal(1, handler.Requests);
    }

    private sealed class ThrowingHandler(Action requested) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requested();
            throw new HttpRequestException("Connection refused.");
        }
    }
}

public sealed class PersistenceAndRestartTests : Lab6ApiTestBase
{
    private sealed record StudentDto(int Id, string StudentNumber, string FullName, string? Contact, bool IsEligible);
    private sealed record EquipmentDto(int Id, string EquipmentCode, string Name, string? Description, bool IsAvailable);
    private sealed record BorrowDto(int Id, int StudentId, int EquipmentId, DateOnly BorrowedDate,
        DateOnly ExpectedReturnDate, DateOnly? ReturnedDate, string Status, string StudentName,
        string StudentNumber, string EquipmentName, string EquipmentCode);

    [PostgresFact]
    public async Task TC6_E08_create_checkout_return_and_fresh_connections_retain_relationships()
    {
        using var studentResponse = await Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = "ST-500", fullName = "Eli Example", contact = (string?)null });
        Assert.Equal(HttpStatusCode.Created, studentResponse.StatusCode);
        var student = (await studentResponse.Content.ReadFromJsonAsync<StudentDto>())!;
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Students\" WHERE \"Id\"=@id AND \"StudentNumber\"='ST-500'", new Npgsql.NpgsqlParameter("id", student.Id)));

        using var equipmentResponse = await Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = "EQ-008", name = "Whiteboard", description = "Demo" });
        Assert.Equal(HttpStatusCode.Created, equipmentResponse.StatusCode);
        var equipment = (await equipmentResponse.Content.ReadFromJsonAsync<EquipmentDto>())!;
        Assert.True(equipment.IsAvailable);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=@id AND \"Availability\"=TRUE", new Npgsql.NpgsqlParameter("id", equipment.Id)));

        using var checkout = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = student.Id, equipmentId = equipment.Id, expectedReturnDate = D.AddDays(2) });
        Assert.Equal(HttpStatusCode.Created, checkout.StatusCode);
        var borrowing = (await checkout.Content.ReadFromJsonAsync<BorrowDto>())!;
        await using (var fresh = new Npgsql.NpgsqlConnection(TestConnectionString))
        {
            await fresh.OpenAsync();
            await using var read = new Npgsql.NpgsqlCommand("SELECT COUNT(*) FROM \"Borrowings\" b JOIN \"Students\" s ON s.\"Id\"=b.\"StudentId\" JOIN \"Equipment\" e ON e.\"Id\"=b.\"EquipmentId\" WHERE b.\"Id\"=@id AND s.\"StudentNumber\"='ST-500' AND e.\"Identifier\"='EQ-008' AND b.\"Status\"='Active'", fresh);
            read.Parameters.AddWithValue("id", borrowing.Id);
            Assert.Equal(1, Convert.ToInt32(await read.ExecuteScalarAsync()));
        }

        using var returnedResponse = await Client.PostAsJsonAsync($"/api/v1/borrowings/{borrowing.Id}/return", new { });
        Assert.Equal(HttpStatusCode.OK, returnedResponse.StatusCode);
        var returned = (await returnedResponse.Content.ReadFromJsonAsync<BorrowDto>())!;
        Assert.Equal("Returned", returned.Status);
        Assert.Equal(D, returned.ReturnedDate);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"Id\"=@id AND \"Status\"='Returned' AND \"ReturnedAt\"=@d", new Npgsql.NpgsqlParameter("id", borrowing.Id), new Npgsql.NpgsqlParameter("d", D)));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=@id AND \"Availability\"=TRUE", new Npgsql.NpgsqlParameter("id", equipment.Id)));
        Assert.Equal("Returned", (await GetJsonAsync<BorrowDto>($"/api/v1/borrowings/{borrowing.Id}")).Status);
    }
}
