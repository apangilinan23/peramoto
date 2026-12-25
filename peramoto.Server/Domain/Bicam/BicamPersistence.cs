namespace peramoto.Server.Domain.Bicam;

public interface IBicamUnitOfWork
{
    IBicamSnapshotRepository Snapshots { get; }
    IBicamProjectRepository Projects { get; }
    IBicamMapRepository Map { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IBicamSnapshotRepository
{
    Task<BicamSnapshotData> GetAsync(CancellationToken cancellationToken);
    Task<byte[]?> GetOverviewBodyAsync(long batchId, CancellationToken cancellationToken);
}

public interface IBicamProjectRepository
{
    Task<IReadOnlyList<BicamProjectRow>> GetPageAsync(long batchId, long? afterId, int take, string? q, CancellationToken cancellationToken);
    Task<BicamProjectRow?> GetAsync(long batchId, long id, CancellationToken cancellationToken);
}

public interface IBicamMapRepository
{
    Task<BicamMapData> GetProjectsAsync(long batchId, BicamMapQuery query, CancellationToken cancellationToken);
    Task<BicamMapFilterData> GetFiltersAsync(long batchId, CancellationToken cancellationToken);
    Task<BicamCandidateData> GetCandidatesAsync(long batchId, BicamMapCandidateQuery query, CancellationToken cancellationToken);
}

public sealed record BicamSnapshotData(long? BatchId, DateTime? PublishedAtUtc, DateTime? FinishedAtUtc, string? Outcome);
public sealed record BicamProjectRow(long Id, string Title, decimal? Amount, string AmountState,
    string? ExternalId, string RequestUri, string RecordLocator, byte[]? Body = null);
public sealed record BicamAgencyRow(long FactId, long Id, string Name, string Role, string RequestUri, string RecordLocator);
public sealed record BicamAreaRow(long Id, string Name, string AreaType, long? ParentAreaId);
public sealed record BicamFilterAgencyRow(long Id, string Name);
public sealed record BicamMapData(IReadOnlyList<BicamMapRow> Rows, IReadOnlyList<BicamAgencyRow> Agencies, long PointCount, long FactCount);
public sealed record BicamMapFilterData(IReadOnlyList<BicamAreaRow> Areas, IReadOnlyList<BicamFilterAgencyRow> Agencies);
public sealed record BicamCandidateRow(long Id, string Title, decimal Latitude, decimal Longitude, decimal? Amount,
    string AmountState, string? DisplayName, string? OsmType, long? OsmId, string? Category, string? PlaceType,
    DateTime? FetchedAtUtc, string RequestUri, string RecordLocator);
public sealed record BicamCandidateData(IReadOnlyList<BicamCandidateRow> Rows, long Count, long Processed, long Total);

public sealed class BicamMapRow
{
    public long FactId { get; init; }
    public long LocationId { get; init; }
    public required string Title { get; init; }
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
    public decimal? Amount { get; init; }
    public required string AmountState { get; init; }
    public long? AreaId { get; init; }
    public required string FactSourceUri { get; init; }
    public required string FactRecordLocator { get; init; }
    public required string LocationSourceName { get; init; }
    public required string LocationSourceType { get; init; }
    public required string LocationSourceUri { get; init; }
    public required string LocationRecordLocator { get; init; }
    public required string IdentityStatus { get; init; }
    public required string LocationType { get; init; }
    public required string VerificationStatus { get; init; }
    public int ConfirmedProjectCount { get; init; }
}
