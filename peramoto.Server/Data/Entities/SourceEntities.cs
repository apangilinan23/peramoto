namespace peramoto.Server.Data.Entities;

public sealed class DataSource
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public required string SourceType { get; set; }
    public string? BaseUrl { get; set; }
    public string? Attribution { get; set; }
}

public sealed class SourceDataset
{
    public long Id { get; set; }
    public long DataSourceId { get; set; }
    public required string DatasetKey { get; set; }
    public int? FiscalYear { get; set; }
    public string? Description { get; set; }
    public string? CoverageNote { get; set; }
}

public sealed class ImportBatch
{
    public long Id { get; set; }
    public long SourceDatasetId { get; set; }
    public required string Status { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? SourceRevision { get; set; }
    public byte[]? Fingerprint { get; set; }
    public required string NormalizerVersion { get; set; }
    public string? FailureSummary { get; set; }
}

public sealed class DatasetPublication
{
    public long SourceDatasetId { get; set; }
    public long? ActiveImportBatchId { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}

public sealed class RawResponse
{
    public long Id { get; set; }
    public long ImportBatchId { get; set; }
    public required string RequestUri { get; set; }
    public required byte[] RequestKey { get; set; }
    public DateTime FetchedAtUtc { get; set; }
    public short HttpStatus { get; set; }
    public string? ContentType { get; set; }
    public string? ETag { get; set; }
    public DateTime? LastModifiedUtc { get; set; }
    public byte[]? ContentSha256 { get; set; }
    public byte[]? Body { get; set; }
    public long? PriorRawResponseId { get; set; }
}

public sealed class SourceObservation
{
    public long Id { get; set; }
    public long RawResponseId { get; set; }
    public required string RecordLocator { get; set; }
    public string? ExternalId { get; set; }
    public required string RecordKind { get; set; }
    public DateTime ObservedAtUtc { get; set; }
}

public sealed class SourceDocument
{
    public long Id { get; set; }
    public long DataSourceId { get; set; }
    public required string Title { get; set; }
    public required string DocumentType { get; set; }
    public string? Publisher { get; set; }
    public string? OfficialUrl { get; set; }
    public string? AccessUrl { get; set; }
    public byte[]? ContentSha256 { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}

public sealed class FactEvidence
{
    public long Id { get; set; }
    public long BudgetFactId { get; set; }
    public long SourceObservationId { get; set; }
    public long? SourceDocumentId { get; set; }
    public string? PageReference { get; set; }
    public string? FieldLocator { get; set; }
    public required string EvidenceRole { get; set; }
}

public sealed class DataSyncHistory
{
    public long Id { get; set; }
    public long SourceDatasetId { get; set; }
    public long? ImportBatchId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public required string Outcome { get; set; }
    public string? Details { get; set; }
    public long? LastSequence { get; set; }
}

public sealed class DatasetCoverage
{
    public long Id { get; set; }
    public long ImportBatchId { get; set; }
    public long? BudgetVersionId { get; set; }
    public required string ScopeDescription { get; set; }
    public required string Completeness { get; set; }
    public string? Limitations { get; set; }
}
