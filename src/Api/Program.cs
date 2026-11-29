using System.Text.Json;
using System.Text.Json.Serialization;
using CampusBorrowing.Api;
using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Domain;
using CampusBorrowing.Infrastructure;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);
var connectionString = Environment.GetEnvironmentVariable("CAMPUSBORROWING_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("CampusBorrowing")
    ?? throw new InvalidOperationException("Set ConnectionStrings:CampusBorrowing in API user-secrets.");
builder.Services.AddPersistence(connectionString);
builder.Services.AddSingleton<IBusinessClock, LocalBusinessClock>();
builder.Services.AddTransient<BorrowEquipmentService>();
builder.Services.AddTransient<ReturnEquipmentService>();
builder.Services.AddTransient<CheckOutMultipleService>();
builder.Services.AddTransient<StudentManagementService>();
builder.Services.AddTransient<EquipmentManagementService>();
builder.Services.AddTransient<CatalogQueryService>();
// Match the published OpenAPI schemas and reject protected/unknown request fields.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
var app = builder.Build();

app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (BadHttpRequestException ex)
    {
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.Clear(); ctx.Response.StatusCode = ex.StatusCode;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new ApiError("validation_error", "The request body or a request field is invalid."));
        }
    }
    catch (Exception)
    {
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.Clear(); ctx.Response.StatusCode = 500;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new ApiError("server_error", "The server could not complete the request."));
        }
    }
});
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/openapi/v1.json", () => Results.Json(OpenApiDocument.Value));

var v1 = app.MapGroup("/api/v1");
v1.MapGet("/equipment", async (bool? available, IEquipmentRepository repo) =>
{
    var rows = available == true ? await repo.GetAvailableAsync() : await repo.GetAllAsync();
    return Results.Ok(rows.Select(ContractMapping.ToDto));
});
v1.MapGet("/students", async (string? search, IStudentRepository repo) =>
{
    var rows = await repo.GetAllAsync(); var q = search?.Trim();
    if (!string.IsNullOrEmpty(q)) rows = rows.Where(s => s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || s.StudentNumber.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    return Results.Ok(rows.Select(ContractMapping.ToDto));
});
v1.MapGet("/students/{id:int}", async (int id, IStudentRepository repo) =>
{
    var row = await repo.GetStudentByIdAsync(id); return row is null ? NotFound("student_not_found", "Student was not found.") : Results.Ok(ContractMapping.ToDto(row));
});
v1.MapPost("/students", async (CreateStudentRequest request, StudentManagementService service) =>
{
    var result = await service.RegisterAsync(request.FullName, request.StudentNumber, request.Contact);
    return result.Success ? Results.Created($"/api/v1/students/{result.Value!.Id}", ContractMapping.ToDto(result.Value)) : MutationError(result.Status, result.Message);
});
v1.MapPut("/students/{id:int}", async (int id, UpdateStudentRequest request, StudentManagementService service, IStudentRepository repo) =>
{
    if (await repo.GetStudentByIdAsync(id) is null) return NotFound("student_not_found", "Student was not found.");
    var result = await service.UpdateAsync(id, request.FullName, request.StudentNumber, request.Contact);
    return result.Success ? Results.Ok(ContractMapping.ToDto(result.Value!)) : MutationError(result.Status, result.Message);
});
v1.MapPatch("/students/{id:int}/eligibility", async (int id, EligibilityRequest request, StudentManagementService service) =>
{
    var result = await service.SetEligibilityAsync(id, request.IsEligible);
    return result.Success ? Results.Ok(ContractMapping.ToDto(result.Value!)) : result.Status == OperationStatus.Rejected ? NotFound("student_not_found", result.Message ?? "Student was not found.") : MutationError(result.Status, result.Message);
});
v1.MapGet("/equipment/{id:int}", async (int id, IEquipmentRepository repo) =>
{
    var row = await repo.GetEquipmentAsync(id); return row is null ? NotFound("equipment_not_found", "Equipment was not found.") : Results.Ok(ContractMapping.ToDto(row));
});
v1.MapPost("/equipment", async (CreateEquipmentRequest request, EquipmentManagementService service) =>
{
    var result = await service.RegisterAsync(request.EquipmentCode, request.Name, null, request.Description);
    return result.Success ? Results.Created($"/api/v1/equipment/{result.Value!.Id}", ContractMapping.ToDto(result.Value)) : MutationError(result.Status, result.Message);
});
v1.MapPut("/equipment/{id:int}", async (int id, UpdateEquipmentRequest request, EquipmentManagementService service, IEquipmentRepository repo) =>
{
    var current = await repo.GetEquipmentAsync(id); if (current is null) return NotFound("equipment_not_found", "Equipment was not found.");
    var result = await service.UpdateAsync(id, request.EquipmentCode, request.Name, current.Type, request.Description);
    return result.Success ? Results.Ok(ContractMapping.ToDto(result.Value!)) : MutationError(result.Status, result.Message);
});
v1.MapPost("/borrowings", async (BorrowRequest request, BorrowEquipmentService service, IStudentRepository students, IEquipmentRepository equipment) =>
{
    if (await students.GetStudentByIdAsync(request.StudentId) is null || await equipment.GetEquipmentAsync(request.EquipmentId) is null) return NotFound("reference_not_found", "Student or equipment was not found.");
    var result = await service.BorrowAsync(request.StudentId, request.EquipmentId, request.ExpectedReturnDate);
    if (!result.Success) return MutationError(result.Status, result.FailureReason, businessConflict: true);
    var row = await LoadOne(result.Borrowing!.Id, app.Services.GetRequiredService<IBorrowingRepository>());
    return row is null ? Results.Problem("Created borrowing could not be read back.") : Results.Created($"/api/v1/borrowings/{row.BorrowingId}", ContractMapping.ToDto(row));
});
v1.MapPost("/checkout-requests", async (CheckoutRequest request, CheckOutMultipleService service, IStudentRepository students, IEquipmentRepository equipment, IBorrowingRepository borrowings) =>
{
    if (request.EquipmentIds is null || request.EquipmentIds.Count < 2 || request.EquipmentIds.Distinct().Count() != request.EquipmentIds.Count) return BadRequest("invalid_checkout", "Select at least two distinct equipment items.");
    if (await students.GetStudentByIdAsync(request.StudentId) is null) return NotFound("student_not_found", "Student was not found.");
    foreach (var id in request.EquipmentIds) if (await equipment.GetEquipmentAsync(id) is null) return NotFound("equipment_not_found", "Equipment was not found.");
    var result = await service.CheckOutAsync(request.StudentId, request.EquipmentIds, request.ExpectedReturnDate);
    if (!result.Success) return MutationError(result.Status, result.Message, businessConflict: true);
    var rows = await borrowings.SearchAsync(null, BorrowingStatusFilter.All, BorrowingSortField.CheckoutDate, SortDirection.Descending);
    var ids = result.Value!.Select(x => x.Id).ToHashSet();
    return Results.Created("/api/v1/borrowings", new { borrowings = rows.Where(x => ids.Contains(x.BorrowingId)).Select(ContractMapping.ToDto) });
});
v1.MapPost("/borrowings/{id:int}/return", async (int id, ReturnEquipmentService service, IBorrowingRepository repo) =>
{
    var result = await service.ReturnAsync(id); if (!result.Success)
    {
        if (result.FailureReason?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true) return NotFound("borrowing_not_found", result.FailureReason);
        return MutationError(result.Status, result.FailureReason, businessConflict: true);
    }
    var row = await LoadOne(id, repo); return row is null ? NotFound("borrowing_not_found", "Borrowing was not found.") : Results.Ok(ContractMapping.ToDto(row));
});
v1.MapGet("/borrowings/{id:int}", async (int id, IBorrowingRepository repo) =>
{
    var row = await LoadOne(id, repo); return row is null ? NotFound("borrowing_not_found", "Borrowing was not found.") : Results.Ok(ContractMapping.ToDto(row));
});
v1.MapGet("/borrowings", async (string? search, string? status, string? sort, string? direction, IBorrowingRepository repo) =>
{
    var f = ParseStatus(status); var sf = ParseSort(sort); var sd = ParseDirection(direction);
    if (f is null || sf is null || sd is null) return BadRequest("invalid_query", "Unsupported status, sort, or direction value.");
    var rows = await repo.SearchAsync(search, f.Value, sf.Value, sd.Value); return Results.Ok(rows.Select(ContractMapping.ToDto));
});
v1.MapGet("/students/{id:int}/borrowings", async (int id, IStudentRepository students, IBorrowingRepository repo) =>
{
    if (await students.GetStudentByIdAsync(id) is null) return NotFound("student_not_found", "Student was not found.");
    return Results.Ok((await repo.GetStudentHistoryAsync(id)).Select(ContractMapping.ToDto));
});
v1.MapGet("/equipment/{id:int}/borrowings", async (int id, IEquipmentRepository equipment, IBorrowingRepository repo) =>
{
    if (await equipment.GetEquipmentAsync(id) is null) return NotFound("equipment_not_found", "Equipment was not found.");
    return Results.Ok((await repo.GetEquipmentHistoryAsync(id)).Select(ContractMapping.ToDto));
});

app.Services.ApplyMigrations();
app.Run();

static IResult NotFound(string code, string message) => Results.Json(new ApiError(code, message), statusCode: 404);
static IResult BadRequest(string code, string message) => Results.Json(new ApiError(code, message), statusCode: 400);
static IResult MutationError(OperationStatus status, string? message, bool businessConflict = false)
{
    if (status == OperationStatus.Rejected)
    {
        var m = message ?? "The request is invalid.";
        if (m.Contains("already exists", StringComparison.OrdinalIgnoreCase)) return Results.Json(new ApiError("duplicate", m), statusCode: 409);
        if (businessConflict && !m.Contains("date", StringComparison.OrdinalIgnoreCase) && !m.Contains("select at least", StringComparison.OrdinalIgnoreCase) && !m.Contains("selected more than once", StringComparison.OrdinalIgnoreCase))
            return Results.Json(new ApiError("conflict", m), statusCode: 409);
        return BadRequest("validation_error", m);
    }
    return status switch
    {
    OperationStatus.Conflict => Results.Json(new ApiError("conflict", message ?? "The data changed. Refresh and retry."), statusCode: 409),
    OperationStatus.UnknownOutcome => Results.Json(new ApiError("outcome_unknown", message ?? "The result is unknown. Refresh before retrying."), statusCode: 500),
    OperationStatus.DatabaseError => Results.Json(new ApiError("server_error", "The server could not save the change."), statusCode: 500),
    _ => Results.Json(new ApiError("server_error", "The server could not save the change."), statusCode: 500)
    };
}
static async Task<BorrowingHistoryRow?> LoadOne(int id, IBorrowingRepository repo) =>
    (await repo.SearchAsync(null, BorrowingStatusFilter.All, BorrowingSortField.CheckoutDate, SortDirection.Descending)).FirstOrDefault(x => x.BorrowingId == id);
static BorrowingStatusFilter? ParseStatus(string? value) => value?.ToLowerInvariant() switch { null or "" or "all" => BorrowingStatusFilter.All, "active" => BorrowingStatusFilter.Active, "returned" => BorrowingStatusFilter.Returned, _ => null };
static BorrowingSortField? ParseSort(string? value) => value?.ToLowerInvariant() switch { null or "" or "borroweddate" => BorrowingSortField.CheckoutDate, "expectedreturndate" => BorrowingSortField.ExpectedReturnDate, _ => null };
static SortDirection? ParseDirection(string? value) => value?.ToLowerInvariant() switch { null or "" or "asc" => SortDirection.Ascending, "desc" => SortDirection.Descending, _ => null };

public partial class Program { }
