using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CampusBorrowing.Lab6.Tests;

public sealed class ManagementApiTests : Lab6ApiTestBase
{
    private sealed record StudentDto(int Id, string StudentNumber, string FullName, string? Contact, bool IsEligible);
    private sealed record EquipmentDto(int Id, string EquipmentCode, string Name, string? Description, bool IsAvailable);
    private sealed record BorrowDto(int Id, int StudentId, int EquipmentId, DateOnly BorrowedDate,
        DateOnly ExpectedReturnDate, DateOnly? ReturnedDate, string Status, string StudentName,
        string StudentNumber, string EquipmentName, string EquipmentCode);
    private sealed record ErrorDto(string Code, string Message);

    [PostgresFact]
    public async Task TC6_U12_registers_student_with_identity_defaults_location_and_persistence()
    {
        using var response = await Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = "ST-500", fullName = "Eli Example", contact = "eli@example.test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = (await response.Content.ReadFromJsonAsync<StudentDto>())!;
        Assert.Equal("ST-500", created.StudentNumber);
        Assert.Equal("Eli Example", created.FullName);
        Assert.Equal("eli@example.test", created.Contact);
        Assert.True(created.IsEligible);
        Assert.Equal($"/api/v1/students/{created.Id}", response.Headers.Location!.ToString());

        var fetched = await GetJsonAsync<StudentDto>(response.Headers.Location.ToString());
        Assert.Equal(created, fetched);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Students\" WHERE \"Id\"=@id AND \"StudentNumberKey\"='ST-500' AND \"IsAllowedToBorrow\"=TRUE", new Npgsql.NpgsqlParameter("id", created.Id)));
    }

    [PostgresFact]
    public async Task TC6_U13_searches_and_updates_student_without_changing_borrowing_links()
    {
        var matches = await GetJsonAsync<List<StudentDto>>("/api/v1/students?search=ST-100");
        Assert.Equal(S1, Assert.Single(matches).Id);
        Assert.Empty(await GetJsonAsync<List<StudentDto>>("/api/v1/students?search=no-such-student"));

        using var response = await Client.PutAsJsonAsync("/api/v1/students/1", new { studentNumber = "ST-100", fullName = "Ada Updated", contact = "ada@example.test" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<StudentDto>())!;
        Assert.Equal(S1, updated.Id);
        Assert.Equal("Ada Updated", updated.FullName);
        Assert.Equal("ada@example.test", updated.Contact);
        var history = await GetJsonAsync<List<BorrowDto>>("/api/v1/students/1/borrowings");
        Assert.Equal(new[] { (1, 1), (1, 3) }, history.Select(x => (x.StudentId, x.EquipmentId)).OrderBy(x => x.Item2));
        Assert.Equal(2, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=1"));
    }

    [PostgresFact]
    public async Task TC6_U14_eligibility_transitions_preserve_return_and_block_only_new_checkout()
    {
        using var restrict = await Client.PatchAsJsonAsync("/api/v1/students/1/eligibility", new { isEligible = false });
        Assert.Equal(HttpStatusCode.OK, restrict.StatusCode);
        var rejected = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S1, equipmentId = E2, expectedReturnDate = D.AddDays(2) });
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        Assert.Equal(0, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=1 AND \"EquipmentId\"=2"));

        using var returned = await Client.PostAsJsonAsync("/api/v1/borrowings/1/return", new { });
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        Assert.Equal("Returned", (await returned.Content.ReadFromJsonAsync<BorrowDto>())!.Status);
        using var permit = await Client.PatchAsJsonAsync("/api/v1/students/1/eligibility", new { isEligible = true });
        Assert.Equal(HttpStatusCode.OK, permit.StatusCode);
        using var borrowed = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S1, equipmentId = E2, expectedReturnDate = D.AddDays(2) });
        Assert.Equal(HttpStatusCode.Created, borrowed.StatusCode);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=1 AND \"EquipmentId\"=2 AND \"Status\"='Active'"));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"Id\"=1 AND \"Status\"='Returned'"));
    }

    [PostgresFact]
    public async Task TC6_U15_registers_equipment_available_and_rejects_duplicate_identifier()
    {
        using var response = await Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = "EQ-008", name = "Whiteboard", description = (string?)null });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var item = (await response.Content.ReadFromJsonAsync<EquipmentDto>())!;
        Assert.Equal("EQ-008", item.EquipmentCode);
        Assert.Equal("Whiteboard", item.Name);
        Assert.True(item.IsAvailable);
        Assert.Equal(item.Id, (await GetJsonAsync<EquipmentDto>(response.Headers.Location.ToString())).Id);

        using var duplicate = await Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = " eq-001 ", name = "Duplicate Camera" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("duplicate", (await duplicate.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"IdentifierKey\"='EQ-008'"));
    }

    [PostgresFact]
    public async Task TC6_U16_updates_descriptive_fields_without_changing_active_state_or_history()
    {
        using var response = await Client.PutAsJsonAsync("/api/v1/equipment/1", new { equipmentCode = "EQ-001", name = "Camera Rev B", description = "Updated description" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = (await response.Content.ReadFromJsonAsync<EquipmentDto>())!;
        Assert.Equal(E1, item.Id);
        Assert.Equal("Camera Rev B", item.Name);
        Assert.False(item.IsAvailable);
        Assert.Contains((await GetJsonAsync<List<BorrowDto>>("/api/v1/equipment/1/borrowings")), x => x.Id == 1 && x.Status == "Active");
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=1 AND \"Availability\"=FALSE AND \"Name\"='Camera Rev B'"));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"EquipmentId\"=1 AND \"Status\"='Active'"));
    }

    [PostgresFact]
    public async Task TC6_E01_normalized_duplicates_are_rejected_by_api_and_postgresql()
    {
        using var studentDuplicate = await Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = " st-100 ", fullName = "Duplicate Ada" });
        Assert.Equal(HttpStatusCode.Conflict, studentDuplicate.StatusCode);
        using var equipmentDuplicate = await Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = " eq-001 ", name = "Duplicate Camera" });
        Assert.Equal(HttpStatusCode.Conflict, equipmentDuplicate.StatusCode);

        await AssertUniqueViolationAsync("INSERT INTO \"Students\" (\"Name\",\"StudentNumber\",\"StudentNumberKey\",\"IsAllowedToBorrow\") VALUES ('Bypass','st-100','ST-100',TRUE)");
        await AssertUniqueViolationAsync("INSERT INTO \"Equipment\" (\"Identifier\",\"IdentifierKey\",\"Name\",\"Availability\") VALUES (' eq-001 ','EQ-001','Bypass',TRUE)");
        Assert.Equal(4, await ScalarIntAsync("SELECT COUNT(*) FROM \"Students\""));
        Assert.Equal(7, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\""));
    }

    [PostgresFact]
    public async Task TC6_E02_limits_allow_exactly_three_and_reject_over_limit_atomically()
    {
        using (var single = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S3, equipmentId = E2, expectedReturnDate = D.AddDays(2) }))
            Assert.Equal(HttpStatusCode.Created, single.StatusCode);
        Assert.Equal(3, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=3 AND \"Status\"='Active'"));

        await ResetFixtureAsync();
        using (var multi = await Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = S1, equipmentIds = new[] { E2, E6 }, expectedReturnDate = D.AddDays(2) }))
            Assert.Equal(HttpStatusCode.Created, multi.StatusCode);
        Assert.Equal(3, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=1 AND \"Status\"='Active'"));

        await ResetFixtureAsync();
        using var overLimit = await Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = S3, equipmentIds = new[] { E2, E6 }, expectedReturnDate = D.AddDays(2) });
        Assert.Equal(HttpStatusCode.Conflict, overLimit.StatusCode);
        Assert.Equal(2, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=3 AND \"Status\"='Active'"));
        Assert.Equal(0, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=3 AND \"EquipmentId\" IN (2,6)"));
        Assert.Equal(2, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\" IN (2,6) AND \"Availability\"=TRUE"));
    }

    [PostgresFact]
    public async Task TC6_E03_protocol_errors_have_correct_status_and_leave_state_unchanged()
    {
        var before = await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\"");
        using (var badJson = await Client.PostAsync("/api/v1/students", new StringContent("{", System.Text.Encoding.UTF8, "application/json")))
        {
            Assert.Equal(HttpStatusCode.BadRequest, badJson.StatusCode);
            Assert.Equal("validation_error", (await badJson.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
        }
        using (var invalidFields = await Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = "", fullName = " " }))
            Assert.Equal(HttpStatusCode.BadRequest, invalidFields.StatusCode);
        using (var invalidDate = await Client.PostAsync("/api/v1/borrowings", new StringContent("{\"studentId\":4,\"equipmentId\":2,\"expectedReturnDate\":\"not-a-date\"}", System.Text.Encoding.UTF8, "application/json")))
            Assert.Equal(HttpStatusCode.BadRequest, invalidDate.StatusCode);
        using (var missing = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S4, equipmentId = 999, expectedReturnDate = D.AddDays(2) }))
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using (var unknown = await Client.GetAsync("/api/v1/unknown-route")) Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        using (var wrongMethod = await Client.DeleteAsync("/api/v1/equipment/1")) Assert.Equal(HttpStatusCode.MethodNotAllowed, wrongMethod.StatusCode);
        using (var conflict = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S2, equipmentId = E2, expectedReturnDate = D.AddDays(2) }))
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(before, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\""));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=2 AND \"Availability\"=TRUE"));
    }

    [PostgresFact]
    public async Task TC6_E04_postgresql_write_failure_rolls_back_multi_checkout()
    {
        await using (var connection = new Npgsql.NpgsqlConnection(TestConnectionString))
        {
            await connection.OpenAsync();
            await using var setup = new Npgsql.NpgsqlCommand("""
                CREATE TABLE lab6_fault_probe (id integer NOT NULL);
                CREATE FUNCTION lab6_fail_second_borrowing_fn() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW."EquipmentId" = 2 THEN INSERT INTO lab6_fault_probe VALUES (1); END IF;
                    IF NEW."EquipmentId" = 6 THEN RAISE EXCEPTION 'lab6 intentional rollback verification'; END IF;
                    RETURN NEW;
                END; $$;
                CREATE TRIGGER lab6_fail_second_borrowing BEFORE INSERT ON "Borrowings"
                FOR EACH ROW EXECUTE FUNCTION lab6_fail_second_borrowing_fn();
                """, connection);
            await setup.ExecuteNonQueryAsync();
        }

        using var response = await Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = S4, equipmentIds = new[] { E2, E6 }, expectedReturnDate = D.AddDays(2) });
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var error = (await response.Content.ReadFromJsonAsync<ErrorDto>())!;
        Assert.Equal("server_error", error.Code);
        Assert.DoesNotContain("intentional", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await ScalarIntAsync("SELECT COUNT(*) FROM lab6_fault_probe"));
        Assert.Equal(4, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\""));
        Assert.Equal(2, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\" IN (2,6) AND \"Availability\"=TRUE"));
    }

    [PostgresFact]
    public async Task TC6_E05_stale_checkout_and_database_constraint_reject_second_active_item()
    {
        using (var first = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S4, equipmentId = E2, expectedReturnDate = D.AddDays(2) }))
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using (var stale = await Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = S1, equipmentId = E2, expectedReturnDate = D.AddDays(2) }))
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await AssertUniqueViolationAsync("INSERT INTO \"Borrowings\" (\"StudentId\",\"EquipmentId\",\"BorrowDate\",\"ExpectedReturnDate\",\"Status\") VALUES (1,2,'2030-01-15','2030-01-17','Active')");
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"EquipmentId\"=2 AND \"Status\"='Active'"));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"StudentId\"=4 AND \"EquipmentId\"=2 AND \"Status\"='Active'"));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=2 AND \"Availability\"=FALSE"));
    }

    [PostgresFact]
    public async Task TC6_E06_optional_fields_clear_and_protected_availability_cannot_be_written()
    {
        using (var student = await Client.PutAsJsonAsync("/api/v1/students/4", new { studentNumber = "ST-400", fullName = "Dani", contact = " " }))
            Assert.Equal(HttpStatusCode.OK, student.StatusCode);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Students\" WHERE \"Id\"=4 AND \"ContactInfo\" IS NULL"));

        using (var equipment = await Client.PutAsJsonAsync("/api/v1/equipment/7", new { equipmentCode = "EQ-007", name = "Speaker", description = " " }))
            Assert.Equal(HttpStatusCode.OK, equipment.StatusCode);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=7 AND \"Description\" IS NULL"));

        using (var blankName = await Client.PutAsJsonAsync("/api/v1/students/4", new { studentNumber = "ST-400", fullName = " ", contact = (string?)null }))
            Assert.Equal(HttpStatusCode.BadRequest, blankName.StatusCode);
        using (var duplicate = await Client.PutAsJsonAsync("/api/v1/students/4", new { studentNumber = "ST-100", fullName = "Dani", contact = (string?)null }))
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using (var protectedField = await Client.PutAsJsonAsync("/api/v1/equipment/1", new { equipmentCode = "EQ-001", name = "Camera", description = (string?)null, isAvailable = true }))
            Assert.Equal(HttpStatusCode.BadRequest, protectedField.StatusCode);
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Equipment\" WHERE \"Id\"=1 AND \"Availability\"=FALSE"));
        Assert.Equal(1, await ScalarIntAsync("SELECT COUNT(*) FROM \"Borrowings\" WHERE \"Id\"=1 AND \"EquipmentId\"=1 AND \"Status\"='Active'"));
    }

    private async Task AssertUniqueViolationAsync(string sql)
    {
        await using var connection = new Npgsql.NpgsqlConnection(TestConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await using var command = new Npgsql.NpgsqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync();
            Assert.Fail("Expected PostgreSQL to reject a duplicate normalized key.");
        }
        catch (Npgsql.PostgresException ex)
        {
            Assert.Equal(Npgsql.PostgresErrorCodes.UniqueViolation, ex.SqlState);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}
