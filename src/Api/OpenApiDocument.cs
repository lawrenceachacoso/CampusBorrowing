namespace CampusBorrowing.Api;

// Kept dependency-free so the contract is available at /openapi/v1.json without
// adding a Swagger package to the student project.
internal static class OpenApiDocument
{
    private static object Ref(string name) => new Dictionary<string, object> { ["$ref"] = $"#/components/schemas/{name}" };
    private static object Json(object schema) => new Dictionary<string, object> { ["application/json"] = new { schema } };
    private static object Response(string description, object? schema = null)
    {
        var response = new Dictionary<string, object> { ["description"] = description };
        if (schema is not null) response["content"] = Json(schema);
        return response;
    }
    private static object Operation(string id, string success, string response, string? request = null, string[]? query = null, bool pathId = false)
    {
        var responses = new Dictionary<string, object>
        {
            [success] = Response("Success", Ref(response)),
            ["400"] = Response("Invalid request", Ref("Error")),
            ["404"] = Response("Record not found", Ref("Error")),
            ["409"] = Response("Business conflict", Ref("Error")),
            ["500"] = Response("Unexpected server or database error", Ref("Error"))
        };
        var operation = new Dictionary<string, object> { ["operationId"] = id, ["responses"] = responses };
        if (request is not null) operation["requestBody"] = new { required = true, content = new Dictionary<string, object> { ["application/json"] = new { schema = Ref(request) } } };
        var parameters = new List<object>();
        if (pathId) parameters.Add(new { name = "id", @in = "path", required = true, schema = new { type = "integer", format = "int32" } });
        if (query is not null)
            foreach (var name in query)
                parameters.Add(new { name, @in = "query", required = false, schema = QuerySchema(name) });
        if (parameters.Count > 0) operation["parameters"] = parameters;
        return operation;
    }

    private static object QuerySchema(string name) => name switch
    {
        "available" => new { type = "boolean" },
        "status" => new { type = "string", @enum = new[] { "All", "Active", "Returned" }, @default = "All" },
        "sort" => new { type = "string", @enum = new[] { "borrowedDate", "expectedReturnDate" }, @default = "borrowedDate" },
        "direction" => new { type = "string", @enum = new[] { "asc", "desc" }, @default = "asc" },
        _ => new { type = "string" }
    };

    private static object Object(string[] required, Dictionary<string, object> properties) => new { type = "object", required, properties, additionalProperties = false };
    private static object String(bool nullable = false) => new { type = "string", nullable };
    private static object Integer() => new { type = "integer", format = "int32" };
    private static object Array(object item) => new { type = "array", items = item };

    public static object Value => new
    {
        openapi = "3.0.3",
        info = new { title = "Campus Borrowing API", version = "v1" },
        servers = new[] { new { url = "/" } },
        paths = new Dictionary<string, object>
        {
            ["/api/v1/equipment"] = new { get = Operation("API-01 ListEquipment", "200", "EquipmentList", query: new[] { "available" }), post = Operation("API-08 CreateEquipment", "201", "Equipment", "CreateEquipmentRequest") },
            ["/api/v1/students"] = new { get = Operation("API-02 ListStudents", "200", "StudentList", query: new[] { "search" }), post = Operation("API-04 CreateStudent", "201", "Student", "CreateStudentRequest") },
            ["/api/v1/students/{id}"] = new { get = Operation("API-03 GetStudent", "200", "Student", pathId: true), put = Operation("API-05 UpdateStudent", "200", "Student", "UpdateStudentRequest", pathId: true) },
            ["/api/v1/students/{id}/eligibility"] = new { patch = Operation("API-06 SetEligibility", "200", "Student", "EligibilityRequest", pathId: true) },
            ["/api/v1/equipment/{id}"] = new { get = Operation("API-07 GetEquipment", "200", "Equipment", pathId: true), put = Operation("API-09 UpdateEquipment", "200", "Equipment", "UpdateEquipmentRequest", pathId: true) },
            ["/api/v1/borrowings"] = new { get = Operation("API-14 SearchBorrowings", "200", "BorrowingList", query: new[] { "search", "status", "sort", "direction" }), post = Operation("API-10 CreateBorrowing", "201", "Borrowing", "BorrowRequest") },
            ["/api/v1/checkout-requests"] = new { post = Operation("API-11 CheckoutMultiple", "201", "CheckoutResponse", "CheckoutRequest") },
            ["/api/v1/borrowings/{id}"] = new { get = Operation("API-13 GetBorrowing", "200", "Borrowing", pathId: true) },
            ["/api/v1/borrowings/{id}/return"] = new { post = Operation("API-12 ReturnBorrowing", "200", "Borrowing", "EmptyObject", pathId: true) },
            ["/api/v1/students/{id}/borrowings"] = new { get = Operation("API-15 StudentHistory", "200", "BorrowingList", pathId: true) },
            ["/api/v1/equipment/{id}/borrowings"] = new { get = Operation("API-16 EquipmentHistory", "200", "BorrowingList", pathId: true) }
        },
        components = new { schemas = Schemas }
    };

    private static Dictionary<string, object> Schemas => new()
    {
        ["Student"] = Object(new[] { "id", "studentNumber", "fullName", "isEligible" }, new() { ["id"] = Integer(), ["studentNumber"] = String(), ["fullName"] = String(), ["contact"] = String(true), ["isEligible"] = new { type = "boolean" } }),
        ["StudentList"] = Array(Ref("Student")),
        ["Equipment"] = Object(new[] { "id", "equipmentCode", "name", "isAvailable" }, new() { ["id"] = Integer(), ["equipmentCode"] = String(), ["name"] = String(), ["description"] = String(true), ["isAvailable"] = new { type = "boolean" } }),
        ["EquipmentList"] = Array(Ref("Equipment")),
        ["Borrowing"] = Object(new[] { "id", "studentId", "equipmentId", "borrowedDate", "expectedReturnDate", "returnedDate", "status", "studentName", "equipmentName" }, new() { ["id"] = Integer(), ["studentId"] = Integer(), ["equipmentId"] = Integer(), ["borrowedDate"] = new { type = "string", format = "date" }, ["expectedReturnDate"] = new { type = "string", format = "date" }, ["returnedDate"] = new { type = "string", format = "date", nullable = true }, ["status"] = new { type = "string", @enum = new[] { "Active", "Returned" } }, ["studentName"] = String(), ["equipmentName"] = String() }),
        ["BorrowingList"] = Array(Ref("Borrowing")),
        ["CheckoutResponse"] = Object(new[] { "borrowings" }, new() { ["borrowings"] = Array(Ref("Borrowing")) }),
        ["CreateStudentRequest"] = Object(new[] { "studentNumber", "fullName" }, new() { ["studentNumber"] = String(), ["fullName"] = String(), ["contact"] = String(true) }),
        ["UpdateStudentRequest"] = Object(new[] { "studentNumber", "fullName" }, new() { ["studentNumber"] = String(), ["fullName"] = String(), ["contact"] = String(true) }),
        ["EligibilityRequest"] = Object(new[] { "isEligible" }, new() { ["isEligible"] = new { type = "boolean" } }),
        ["CreateEquipmentRequest"] = Object(new[] { "equipmentCode", "name" }, new() { ["equipmentCode"] = String(), ["name"] = String(), ["description"] = String(true) }),
        ["UpdateEquipmentRequest"] = Object(new[] { "equipmentCode", "name" }, new() { ["equipmentCode"] = String(), ["name"] = String(), ["description"] = String(true) }),
        ["BorrowRequest"] = Object(new[] { "studentId", "equipmentId", "expectedReturnDate" }, new() { ["studentId"] = Integer(), ["equipmentId"] = Integer(), ["expectedReturnDate"] = new { type = "string", format = "date" } }),
        ["CheckoutRequest"] = Object(new[] { "studentId", "equipmentIds", "expectedReturnDate" }, new() { ["studentId"] = Integer(), ["equipmentIds"] = Array(Integer()), ["expectedReturnDate"] = new { type = "string", format = "date" } }),
        ["EmptyObject"] = Object(System.Array.Empty<string>(), new Dictionary<string, object>()),
        ["Error"] = Object(new[] { "code", "message" }, new() { ["code"] = String(), ["message"] = String() })
    };
}
