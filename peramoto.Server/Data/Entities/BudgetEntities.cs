namespace peramoto.Server.Data.Entities;

public sealed class BudgetVersion
{
    public long Id { get; set; }
    public int FiscalYear { get; set; }
    public required string Stage { get; set; }
    public required string Reading { get; set; }
    public required string Status { get; set; }
    public required string Label { get; set; }
}

public sealed class BudgetFact
{
    public long Id { get; set; }
    public long ImportBatchId { get; set; }
    public long BudgetVersionId { get; set; }
    public long? ParentBudgetFactId { get; set; }
    public required string FactKind { get; set; }
    public required string Title { get; set; }
    public decimal? Amount { get; set; }
    public required string AmountState { get; set; }
    public required string CurrencyCode { get; set; }
    public string? AppropriationScope { get; set; }
    public long SourceObservationId { get; set; }
}

public sealed class FactAgency
{
    public long Id { get; set; }
    public long BudgetFactId { get; set; }
    public long AgencyId { get; set; }
    public required string Role { get; set; }
    public decimal? AttributedAmount { get; set; }
    public required string AttributionMethod { get; set; }
    public long SourceObservationId { get; set; }
}

public sealed class FactProjectLink
{
    public long Id { get; set; }
    public long BudgetFactId { get; set; }
    public long ProjectId { get; set; }
    public required string RelationshipType { get; set; }
    public required string DecisionStatus { get; set; }
    public string? MatchMethod { get; set; }
    public decimal? Confidence { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public long? SourceObservationId { get; set; }
}

public sealed class FactMatchReview
{
    public long Id { get; set; }
    public long FactProjectLinkId { get; set; }
    public required string Decision { get; set; }
    public required string Reason { get; set; }
    public DateTime ReviewedAtUtc { get; set; }
    public required string ReviewerReference { get; set; }
}
