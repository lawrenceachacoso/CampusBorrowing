using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Text.Json;
using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Application.Models;
using CampusBorrowing.Domain;

namespace CampusBorrowing.Desktop.Services;

internal sealed class ApiRepositories(HttpClient http) : IStudentRepository, IEquipmentRepository, IBorrowingRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record StudentDto(int Id, string StudentNumber, string FullName, string? Contact, bool IsEligible);
    private sealed record EquipmentDto(int Id, string EquipmentCode, string Name, string? Description, bool IsAvailable);
    private sealed record BorrowDto(int Id, int StudentId, int EquipmentId, DateOnly BorrowedDate,
        DateOnly ExpectedReturnDate, DateOnly? ReturnedDate, string Status, string StudentName,
        string StudentNumber, string EquipmentName, string EquipmentCode);
    private sealed record ErrorDto(string Code, string Message);
    private sealed record CheckoutDto(int StudentId, IReadOnlyList<int> EquipmentIds, DateOnly ExpectedReturnDate);
    private sealed record BorrowRequestDto(int StudentId, int EquipmentId, DateOnly ExpectedReturnDate);

    public async Task<Student?> GetStudentByIdAsync(int id)
    {
        var response = await http.GetAsync($"api/v1/students/{id}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return ToStudent((await response.Content.ReadFromJsonAsync<StudentDto>(Json))!);
    }
    async Task<List<Student>> IStudentRepository.GetAllAsync() => (await Get<List<StudentDto>>("api/v1/students")).Select(ToStudent).ToList();
    public Task<OperationResult<Student>> RegisterAsync(Student student) => Write<StudentDto, Student>(HttpMethod.Post, "api/v1/students", new { studentNumber = student.StudentNumber, fullName = student.Name, contact = student.ContactInfo }, ToStudent);
    public Task<OperationResult<Student>> UpdateDetailsAsync(int id, string name, string studentNumber, string? contactInfo) => Write<StudentDto, Student>(HttpMethod.Put, $"api/v1/students/{id}", new { studentNumber, fullName = name, contact = contactInfo }, ToStudent);
    public Task<OperationResult<Student>> SetEligibilityAsync(int id, bool isAllowedToBorrow) => Write<StudentDto, Student>(HttpMethod.Patch, $"api/v1/students/{id}/eligibility", new { isEligible = isAllowedToBorrow }, ToStudent);

    public async Task<Equipment?> GetEquipmentAsync(int id)
    {
        var response = await http.GetAsync($"api/v1/equipment/{id}");
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode(); return ToEquipment((await response.Content.ReadFromJsonAsync<EquipmentDto>(Json))!);
    }
    async Task<List<Equipment>> IEquipmentRepository.GetAllAsync() => (await Get<List<EquipmentDto>>("api/v1/equipment")).Select(ToEquipment).ToList();
    public async Task<List<Equipment>> GetAvailableAsync() => (await Get<List<EquipmentDto>>("api/v1/equipment?available=true")).Select(ToEquipment).ToList();
    public Task<OperationResult<Equipment>> RegisterAsync(Equipment equipment) => Write<EquipmentDto, Equipment>(HttpMethod.Post, "api/v1/equipment", new { equipmentCode = equipment.Identifier, name = equipment.Name, description = equipment.Description ?? equipment.Type }, ToEquipment);
    public Task<OperationResult<Equipment>> UpdateDetailsAsync(int id, string identifier, string name, string? type, string? description) => Write<EquipmentDto, Equipment>(HttpMethod.Put, $"api/v1/equipment/{id}", new { equipmentCode = identifier, name, description = description ?? type }, ToEquipment);

    public async Task<List<ActiveBorrowingDetails>> GetActiveBorrowingDetailsAsync(CancellationToken ct = default) =>
        (await Get<List<BorrowDto>>("api/v1/borrowings?status=Active", ct)).Select(b => new ActiveBorrowingDetails(b.Id,b.StudentName,b.EquipmentName,b.BorrowedDate,b.ExpectedReturnDate)).ToList();
    public async Task<List<BorrowingHistoryRow>> GetStudentHistoryAsync(int studentId, CancellationToken ct = default) =>
        (await Get<List<BorrowDto>>($"api/v1/students/{studentId}/borrowings", ct)).Select(ToHistory).ToList();
    public async Task<List<BorrowingHistoryRow>> GetEquipmentHistoryAsync(int equipmentId, CancellationToken ct = default) =>
        (await Get<List<BorrowDto>>($"api/v1/equipment/{equipmentId}/borrowings", ct)).Select(ToHistory).ToList();
    public async Task<List<BorrowingHistoryRow>> SearchAsync(string? text, BorrowingStatusFilter status, BorrowingSortField sortField, SortDirection direction, CancellationToken ct = default)
    {
        var q = new List<string>(); if (!string.IsNullOrWhiteSpace(text)) q.Add("search=" + Uri.EscapeDataString(text.Trim()));
        q.Add("status=" + status); q.Add("sort=" + (sortField == BorrowingSortField.CheckoutDate ? "borrowedDate" : "expectedReturnDate")); q.Add("direction=" + (direction == SortDirection.Ascending ? "asc" : "desc"));
        return (await Get<List<BorrowDto>>("api/v1/borrowings?" + string.Join("&", q), ct)).Select(ToHistory).ToList();
    }
    public async Task<OperationResult<IReadOnlyList<Borrowing>>> CheckOutAsync(int studentId, IReadOnlyList<int> equipmentIds, DateOnly checkoutDate, DateOnly expectedReturnDate, CancellationToken ct = default)
    {
        if (equipmentIds.Count == 1)
        {
            var r = await Send<BorrowDto>(HttpMethod.Post, "api/v1/borrowings", new BorrowRequestDto(studentId,equipmentIds[0],expectedReturnDate), ct);
            return r.Success ? OperationResult<IReadOnlyList<Borrowing>>.Ok(new[] { ToBorrow(r.Value!) }) : OperationResult<IReadOnlyList<Borrowing>>.Fail(r.Status,r.Message!);
        }
        var multi = await Send<CheckoutResponse>(HttpMethod.Post,"api/v1/checkout-requests",new CheckoutDto(studentId,equipmentIds,expectedReturnDate),ct);
        return multi.Success ? OperationResult<IReadOnlyList<Borrowing>>.Ok(multi.Value!.Borrowings.Select(ToBorrow).ToList()) : OperationResult<IReadOnlyList<Borrowing>>.Fail(multi.Status,multi.Message!);
    }
    public async Task<OperationResult<Borrowing>> ReturnAsync(int borrowingId, DateOnly returnedOn, CancellationToken ct = default)
    {
        var r = await Send<BorrowDto>(HttpMethod.Post,$"api/v1/borrowings/{borrowingId}/return",new { },ct);
        return r.Success ? OperationResult<Borrowing>.Ok(ToBorrow(r.Value!)) : OperationResult<Borrowing>.Fail(r.Status,r.Message!);
    }

    private sealed record CheckoutResponse(List<BorrowDto> Borrowings);
    private async Task<T> Get<T>(string path, CancellationToken ct = default)
    {
        try { return (await http.GetFromJsonAsync<T>(path, Json, ct))!; }
        catch (HttpRequestException ex) { throw new HttpRequestException(TransportMessage(ex), ex, ex.StatusCode); }
    }
    private async Task<OperationResult<TResult>> Write<TDto,TResult>(HttpMethod method,string path,object body,Func<TDto,TResult> map)
    {
        var r=await Send<TDto>(method,path,body); return r.Success ? OperationResult<TResult>.Ok(map(r.Value!)) : OperationResult<TResult>.Fail(r.Status,r.Message!);
    }
    private async Task<OperationResult<T>> Send<T>(HttpMethod method,string path,object body,CancellationToken ct=default)
    {
        using var request=new HttpRequestMessage(method,path){Content=JsonContent.Create(body,options:Json)};
        HttpResponseMessage response;
        try { response=await http.SendAsync(request,ct); }
        catch (HttpRequestException ex) { return OperationResult<T>.Fail(OperationStatus.DatabaseError,TransportMessage(ex)); }
        using (response)
        {
        if(response.IsSuccessStatusCode) return OperationResult<T>.Ok((await response.Content.ReadFromJsonAsync<T>(Json,ct))!);
        var message="The API request failed.";
        ErrorDto? error = null;
        try { error=await response.Content.ReadFromJsonAsync<ErrorDto>(Json,ct); message=error?.Message??message; } catch {}
        var status=error?.Code switch
        {
            "outcome_unknown" => OperationStatus.UnknownOutcome,
            "conflict" => OperationStatus.Conflict,
            "validation_error" or "invalid_query" or "invalid_checkout" or "duplicate" => OperationStatus.Rejected,
            _ => response.StatusCode switch { HttpStatusCode.BadRequest=>OperationStatus.Rejected,HttpStatusCode.NotFound=>OperationStatus.Rejected,HttpStatusCode.Conflict=>OperationStatus.Conflict,_=>OperationStatus.DatabaseError }
        };
        return OperationResult<T>.Fail(status,message);
        }
    }
    private static string TransportMessage(HttpRequestException ex) => ex.StatusCode is null
        ? "Cannot reach the Campus Borrowing API. Check that the API is running and its URL is correct."
        : $"The API responded with HTTP {(int)ex.StatusCode.Value}; the server could not complete the request.";
    private static Student ToStudent(StudentDto d)=>new(d.Id,d.FullName,d.StudentNumber,d.IsEligible,d.Contact);
    private static Equipment ToEquipment(EquipmentDto d)=>new(d.Id,d.Name,null,d.IsAvailable,d.EquipmentCode,d.Description);
    private static BorrowingHistoryRow ToHistory(BorrowDto d)=>new(d.Id,d.StudentId,d.StudentName,d.StudentNumber,d.EquipmentId,d.EquipmentName,d.EquipmentCode,d.BorrowedDate,d.ExpectedReturnDate,Enum.Parse<BorrowingStatus>(d.Status),d.ReturnedDate);
    private static Borrowing ToBorrow(BorrowDto d){var b=new Borrowing(d.Id,d.StudentId,d.EquipmentId,d.BorrowedDate,d.ExpectedReturnDate);if(d.ReturnedDate is { } ret)b.Return(ret);return b;}
}
