using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusBorrowing.Lab6.Tests;

public sealed class UseCaseApiTests : Lab6ApiTestBase
{
    private sealed record EquipmentDto(int Id, string EquipmentCode, string Name, string? Description, bool IsAvailable);
    private sealed record StudentDto(int Id, string StudentNumber, string FullName, string? Contact, bool IsEligible);
    private sealed record BorrowDto(int Id, int StudentId, int EquipmentId, DateOnly BorrowedDate,
        DateOnly ExpectedReturnDate, DateOnly? ReturnedDate, string Status, string StudentName,
        string StudentNumber, string EquipmentName, string EquipmentCode);
    private sealed record ErrorDto(string Code, string Message);

    [PostgresFact]
    public async Task TC6_U01_catalog_and_openapi_contracts()
    {
        var catalog = await GetJsonAsync<List<EquipmentDto>>("/api/v1/equipment");
        Assert.Equal(7, catalog.Count);
        Assert.Equal(new[] { "EQ-001", "EQ-002", "EQ-003", "EQ-004", "EQ-005", "EQ-006", "EQ-007" }, catalog.OrderBy(x => x.Id).Select(x => x.EquipmentCode));
        Assert.Equal(new[] { "Camera", "Laptop", "Projector", "Tablet", "Microphone", "Tripod", "Speaker" }, catalog.OrderBy(x => x.Id).Select(x => x.Name));
        Assert.Equal(new[] { false, true, true, false, false, true, true }, catalog.OrderBy(x => x.Id).Select(x => x.IsAvailable));

        await ResetFixtureAsync(includeBorrowings: false);
        using (var connection = new Npgsql.NpgsqlConnection(TestConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new Npgsql.NpgsqlCommand("DELETE FROM \"Equipment\"", connection);
            await command.ExecuteNonQueryAsync();
        }
        Assert.Empty(await GetJsonAsync<List<EquipmentDto>>("/api/v1/equipment"));

        using var openApi = JsonDocument.Parse(await Client.GetStringAsync("/openapi/v1.json"));
        Assert.Equal("3.0.3", openApi.RootElement.GetProperty("openapi").GetString());
        var paths = openApi.RootElement.GetProperty("paths");
        Assert.Contains("get", paths.GetProperty("/api/v1/equipment").EnumerateObject().Select(x => x.Name));
        Assert.Contains("post", paths.GetProperty("/api/v1/checkout-requests").EnumerateObject().Select(x => x.Name));
        var documentedContracts = paths.EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString()!.Split(' ')[0])
            .ToHashSet(StringComparer.Ordinal);
        Assert.Equal(Enumerable.Range(1, 16).Select(id => $"API-{id:D2}").Order(), documentedContracts.Order());
    }

    [PostgresFact]
    public async Task TC6_U02_available_filter_includes_only_available_items()
    {
        var rows = await GetJsonAsync<List<EquipmentDto>>("/api/v1/equipment?available=true");
        Assert.Equal(new[] { 2, 3, 6, 7 }, rows.Select(x => x.Id).Order());
        Assert.DoesNotContain(rows, x => new[] { 1, 4, 5 }.Contains(x.Id));

        await using var connection = new Npgsql.NpgsqlConnection(TestConnectionString);
        await connection.OpenAsync();
        await using (var command = new Npgsql.NpgsqlCommand("UPDATE \"Equipment\" SET \"Availability\" = FALSE", connection))
            await command.ExecuteNonQueryAsync();
        Assert.Empty(await GetJsonAsync<List<EquipmentDto>>("/api/v1/equipment?available=true"));
    }

    [PostgresFact]
    public async Task TC6_U03_single_borrowing_is_returned_and_persisted()
    {
        var due = D.AddDays(2);
        using var response = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S4, equipmentId = E2, expectedReturnDate = due });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = (await response.Content.ReadFromJsonAsync<BorrowDto>())!;
        Assert.Equal(S4, created.StudentId);
        Assert.Equal(E2, created.EquipmentId);
        Assert.Equal(D, created.BorrowedDate);
        Assert.Equal(due, created.ExpectedReturnDate);
        Assert.Equal("Active", created.Status);
        Assert.Equal($"/api/v1/borrowings/{created.Id}", response.Headers.Location!.ToString());

        var readback = await GetJsonAsync<BorrowDto>(response.Headers.Location.ToString());
        Assert.Equal(created.Id, readback.Id);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=4 AND \"EquipmentId\"=2 AND \"Status\"='Active'"));
        Assert.Equal(0, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=2 AND \"Availability\"=TRUE"));
    }

    [PostgresFact]
    public async Task TC6_U04_active_borrowings_join_correct_students_and_equipment()
    {
        var active = await GetJsonAsync<List<BorrowDto>>("/api/v1/borrowings?status=Active");
        Assert.Equal(new[] { 1, 3, 4 }, active.Select(x => x.Id).Order());
        Assert.All(active, row => Assert.Equal("Active", row.Status));
        Assert.DoesNotContain(active, row => row.EquipmentId == E3);
        Assert.Equal("Ada", active.Single(x => x.EquipmentId == E1).StudentName);
        Assert.Equal("Cara", active.Single(x => x.EquipmentId == E4).StudentName);
        Assert.Equal("Tablet", active.Single(x => x.EquipmentId == E4).EquipmentName);
    }

    [PostgresFact]
    public async Task TC6_U05_return_preserves_history_and_repeat_is_conflict()
    {
        using var returnedResponse = await Client.PostAsJsonAsync("/api/v1/borrowings/1/return", new { });
        Assert.Equal(HttpStatusCode.OK, returnedResponse.StatusCode);
        var returned = (await returnedResponse.Content.ReadFromJsonAsync<BorrowDto>())!;
        Assert.Equal(1, returned.Id);
        Assert.Equal(S1, returned.StudentId);
        Assert.Equal(E1, returned.EquipmentId);
        Assert.Equal("Returned", returned.Status);
        Assert.Equal(D, returned.ReturnedDate);

        var get = await GetJsonAsync<BorrowDto>("/api/v1/borrowings/1");
        Assert.Equal("Returned", get.Status);
        using var repeated = await Client.PostAsJsonAsync("/api/v1/borrowings/1/return", new { });
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        var error = (await repeated.Content.ReadFromJsonAsync<ErrorDto>())!;
        Assert.Equal("conflict", error.Code);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"Id\"=1 AND \"StudentId\"=1 AND \"EquipmentId\"=1 AND \"Status\"='Returned' AND \"ReturnedAt\"=@d", new Npgsql.NpgsqlParameter("d", D)));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=1 AND \"Availability\"=TRUE"));
    }

    [PostgresFact]
    public async Task TC6_U06_multi_checkout_commits_both_records_and_item_states()
    {
        using var response = await Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = S4, equipmentIds = new[] { E2, E6 }, expectedReturnDate = D.AddDays(2) });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var records = payload.RootElement.GetProperty("borrowings").EnumerateArray().ToArray();
        Assert.Equal(2, records.Length);
        Assert.Equal(new[] { E2, E6 }, records.Select(x => x.GetProperty("equipmentId").GetInt32()).Order());
        Assert.All(records, row => Assert.Equal(S4, row.GetProperty("studentId").GetInt32()));
        Assert.Equal(2, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=4 AND \"EquipmentId\" IN (2,6) AND \"Status\"='Active'"));
        Assert.Equal(0, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\" IN (2,6) AND \"Availability\"=TRUE"));
    }

    [PostgresFact]
    public async Task TC6_U07_student_history_has_dates_status_and_empty_or_missing_distinctions()
    {
        var history = await GetJsonAsync<List<BorrowDto>>("/api/v1/students/1/borrowings");
        Assert.Equal(new[] { 1, 2 }, history.Select(x => x.Id).Order());
        Assert.All(history, row => Assert.Equal(S1, row.StudentId));
        Assert.Equal("Active", history.Single(x => x.Id == 1).Status);
        Assert.Equal("Returned", history.Single(x => x.Id == 2).Status);
        Assert.Equal(D.AddDays(-9), history.Single(x => x.Id == 1).BorrowedDate);
        Assert.Empty(await GetJsonAsync<List<BorrowDto>>("/api/v1/students/4/borrowings"));
        using var missing = await Client.GetAsync("/api/v1/students/999/borrowings");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [PostgresFact]
    public async Task TC6_U08_equipment_history_filters_and_distinguishes_empty_or_missing()
    {
        var e1 = await GetJsonAsync<List<BorrowDto>>("/api/v1/equipment/1/borrowings");
        Assert.Equal(1, Assert.Single(e1).StudentId);
        Assert.Equal("Active", e1[0].Status);
        var e3 = await GetJsonAsync<List<BorrowDto>>("/api/v1/equipment/3/borrowings");
        Assert.Equal("Returned", Assert.Single(e3).Status);
        Assert.Equal(1, e3[0].StudentId);
        Assert.Empty(await GetJsonAsync<List<BorrowDto>>("/api/v1/equipment/2/borrowings"));
        using var missing = await Client.GetAsync("/api/v1/equipment/999/borrowings");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [PostgresFact]
    public async Task TC6_U09_search_filters_and_sorts_deterministically()
    {
        Assert.Equal(new[] { 1, 2 }, (await Search("ada")).Select(x => x.Id).Order());
        Assert.Equal(new[] { 3, 4 }, (await Search("ST-300")).Select(x => x.Id).Order());
        Assert.Equal(4, Assert.Single(await Search("micro" )).Id);
        Assert.Empty(await Search("not-a-real-name"));
        Assert.Equal(new[] { 1, 3, 4 }, (await Search(status: "Active")).Select(x => x.Id).Order());
        Assert.Equal(new[] { 2 }, (await Search(status: "Returned")).Select(x => x.Id));
        Assert.Equal(new[] { 3, 4 }, (await Search("ST-300", "Active")).Select(x => x.Id).Order());

        Assert.Equal(new[] { 1, 2, 3, 4 }, (await Search(sort: "borrowedDate", direction: "asc")).Select(x => x.Id));
        Assert.Equal(new[] { 3, 4, 2, 1 }, (await Search(sort: "borrowedDate", direction: "desc")).Select(x => x.Id));
        Assert.Equal(new[] { 1, 2, 3, 4 }, (await Search(sort: "expectedReturnDate", direction: "asc")).Select(x => x.Id));
        Assert.Equal(new[] { 2, 3, 4, 1 }, (await Search(sort: "expectedReturnDate", direction: "desc")).Select(x => x.Id));
    }

    private async Task<List<BorrowDto>> Search(string? search = null, string status = "All", string sort = "borrowedDate", string direction = "asc")
    {
        var query = new List<string>();
        if (search is not null) query.Add("search=" + Uri.EscapeDataString(search));
        query.Add("status=" + status);
        query.Add("sort=" + sort);
        query.Add("direction=" + direction);
        return await GetJsonAsync<List<BorrowDto>>("/api/v1/borrowings?" + string.Join("&", query));
    }
}
