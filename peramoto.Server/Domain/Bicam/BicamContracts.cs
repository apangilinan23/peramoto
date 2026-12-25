using System.Text.Json;

namespace peramoto.Server.Domain.Bicam;

public sealed record BicamSnapshotDto(long? BatchId, DateTimeOffset? PublishedAtUtc, DateTimeOffset? LastCheckedAtUtc, string State);
public sealed record BicamOverviewDto(BicamSnapshotDto Snapshot, string Attribution, JsonElement SourceResponse);
public sealed record BicamProjectDto(string Id, string Title, string? AmountPhp, string AmountState, string? SourceRecordId, string SourceRequestUri, string SourceRecordLocator);
public sealed record BicamProjectsDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamProjectDto> Items, string? NextAfterId);
public sealed record BicamProjectDetailDto(BicamSnapshotDto Snapshot, BicamProjectDto Project, JsonElement SourceRecord);

public sealed class BicamMapQuery
{
    public decimal? South { get; set; }
    public decimal? North { get; set; }
    public decimal? West { get; set; }
    public decimal? East { get; set; }
    public string? Q { get; set; }
    public long? AreaId { get; set; }
    public long? AgencyId { get; set; }
    public long? BatchId { get; set; }
    public long? AfterFactId { get; set; }
    public long? AfterLocationId { get; set; }
    public int Limit { get; set; } = 100;

    public bool IsValid => BicamRules.ValidBounds(South, North, West, East) && Limit is >= 1 and <= 500 &&
        (Q is null || Q.Length <= 200) && !(AreaId < 1 || AgencyId < 1 || BatchId < 1 || AfterFactId < 1 || AfterLocationId < 1) &&
        (AfterFactId is null) == (AfterLocationId is null) && (AfterFactId is null || BatchId is not null);
}

public sealed record BicamMapPointDto(string Id, string LocationId, string Title, decimal Latitude, decimal Longitude,
    string? AmountPhp, string AmountState, string? AreaId, string SourceRequestUri, string SourceRecordLocator,
    string LocationSourceName, string LocationSourceType, string LocationSourceUri, string LocationRecordLocator,
    IReadOnlyList<BicamMapAgencyDto> Agencies)
{
    public string LocationType => "Exact";
    public string VerificationStatus => "Verified";
}
public sealed record BicamMapAgencyDto(string Id, string Name, string Role, string SourceRequestUri, string SourceRecordLocator);
public sealed record BicamMapPageDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamMapPointDto> Items,
    string PointCount, string SourceRowCount, string? NextAfterFactId, string? NextAfterLocationId, string CoverageNote)
{
    public int FiscalYear => 2027;
    public string BudgetVersion => "Bicam";
}
public sealed record BicamMapAreaDto(string Id, string Name, string AreaType, string? ParentAreaId);
public sealed record BicamMapFilterAgencyDto(string Id, string Name);
public sealed record BicamMapFiltersDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamMapAreaDto> Areas, IReadOnlyList<BicamMapFilterAgencyDto> Agencies);
public sealed record BicamPlaceNamesDto(IReadOnlyList<string> Items);
public sealed record GazetteerPlace(string Code, string Name, string Kind, string? Province, string Region,
    decimal? Latitude, decimal? Longitude);
public sealed record BicamGazetteerSuggestionDto(string Id, string Title, string? AmountPhp, string AmountState,
    string SourceRequestUri, string SourceRecordLocator, IReadOnlyList<GazetteerPlace> Places);
public sealed record BicamGazetteerSuggestionsDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamGazetteerSuggestionDto> Items, string? NextAfterId)
{
    public string Attribution => "Philippine Statistics Authority, Philippine Standard Geographic Code (2Q 2026); reference points derived from PSA/NAMRIA boundaries (4Q 2023) via Tenasia/ph-psgc and faeldon/philippines-json-maps.";
    public string CoverageNote => "Place names are unverified text matches and may be ambiguous or unrelated to the project. Reference points identify administrative areas, not project sites; provinces have no point.";
}
public sealed class BicamMapCandidateQuery
{
    public decimal? South { get; set; }
    public decimal? North { get; set; }
    public decimal? West { get; set; }
    public decimal? East { get; set; }
    public string? Q { get; set; }
    public long? BatchId { get; set; }
    public long? AfterFactId { get; set; }
    public int Limit { get; set; } = 100;

    public bool IsValid => BicamRules.ValidBounds(South, North, West, East) && Limit is >= 1 and <= 500 &&
        (Q is null || Q.Length <= 200) && !(BatchId < 1 || AfterFactId < 1) && (AfterFactId is null || BatchId is not null);
}
public sealed record BicamMapCandidateDto(string Id, string Title, decimal Latitude, decimal Longitude, string? AmountPhp,
    string AmountState, string? MatchedPlace, string? OsmType, string? OsmId, string? Category, string? PlaceType,
    DateTimeOffset? GeocodedAtUtc, string SourceRequestUri, string SourceRecordLocator)
{
    public string VerificationStatus => "Unverified";
    public string LocationType => "GeocodedCandidate";
}
public sealed record BicamMapCandidatesDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamMapCandidateDto> Items,
    string CandidateCount, string ProcessedSourceRows, string TotalSourceRows, string? NextAfterFactId, string CoverageNote)
{
    public string GeocoderAttribution => "© OpenStreetMap contributors";
}
