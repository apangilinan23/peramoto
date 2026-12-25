using System.Text.Json;
using System.Text.Json.Serialization;

namespace peramoto.Server.BetterGov;

public sealed record BicamValidators(string? ETag = null, DateTimeOffset? LastModified = null);

public sealed record BicamResponse<T>(
    Uri RequestUri,
    int StatusCode,
    string? ETag,
    DateTimeOffset? LastModified,
    string? ContentType,
    byte[]? RawBody,
    byte[]? ContentSha256,
    BicamEnvelope<T>? Envelope);

public sealed class BicamInvalidPayloadException(BicamResponse<object> response, JsonException innerException)
    : JsonException("Invalid BetterGov Bicam response.", innerException)
{
    public BicamResponse<object> Response { get; } = response;
}

public sealed class BicamEnvelope<T>
{
    public required BicamMetadata Meta { get; init; }
    public required T Data { get; init; }
    public string? NextCursor { get; init; }
}

public sealed class BicamMetadata
{
    public required string Dataset { get; init; }
    public required int FiscalYear { get; init; }
    public required string Currency { get; init; }
    public required string Scale { get; init; }
    public bool? Final { get; init; }
    public string? Source { get; init; }
    public string? Notice { get; init; }
    public DateTimeOffset? AmountsBuiltAt { get; init; }
    public DateTimeOffset? LastDecisionAt { get; init; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed class BicamOverview
{
    public required string Title { get; init; }
    public required List<BicamDepartmentSummary> Departments { get; init; }
    public JsonElement Totals { get; init; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed class BicamDepartmentSummary
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public decimal? NepPhp { get; init; }
    public decimal? HousePhp { get; init; }
    public decimal? SenatePhp { get; init; }
    public decimal? BicamPhp { get; init; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed class BicamDepartmentPage
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required BicamPageCounts Items { get; init; }
    public required List<BicamRow> Rows { get; init; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed class BicamPageCounts
{
    public required int Total { get; init; }
    public required int Returned { get; init; }
    public required int Offset { get; init; }
}

public sealed class BicamRow
{
    public required string Id { get; init; }
    public required string Kind { get; init; }
    public string? ParentId { get; init; }
    public string? Title { get; init; }
    public string? Agency { get; init; }
    public List<string>? Headings { get; init; }
    public string? Status { get; init; }
    public decimal? NepPhp { get; init; }
    public decimal? HousePhp { get; init; }
    public decimal? SenatePhp { get; init; }
    public decimal? BicamPhp { get; init; }
    public Dictionary<string, string?>? PdfPages { get; init; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed class BicamChange
{
    public required long Seq { get; init; }
    public required DateTimeOffset At { get; init; }
    public required string ItemId { get; init; }
    public required string DepartmentId { get; init; }
    public required string Change { get; init; }
    public decimal? BicamPhp { get; init; }
    public decimal? PreviousDecisionPhp { get; init; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Additional { get; init; }
}

public sealed record BicamDepartmentQuery(
    int? Limit = null,
    string? Cursor = null,
    string? SenateStatus = null,
    string? BicamMove = null,
    bool? Changed = null,
    string? Differ = null,
    string? Search = null);

public sealed record BicamChangesQuery(
    string? Department = null,
    long? Since = null,
    int? Limit = null,
    string? Cursor = null);
