namespace peramoto.Server.Data.Entities;

public sealed class Project
{
    public long Id { get; set; }
    public required string CanonicalName { get; set; }
    public string? Description { get; set; }
    public long? ProjectCategoryId { get; set; }
    public required string IdentityStatus { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class ProjectCategory
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public long? ParentCategoryId { get; set; }
}

public sealed class Agency
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public required string AgencyType { get; set; }
    public long? ParentAgencyId { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}

public sealed class ProjectAgency
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long AgencyId { get; set; }
    public required string Role { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public long SourceObservationId { get; set; }
}

public sealed class GeographicArea
{
    public long Id { get; set; }
    public required string AreaType { get; set; }
    public required string Name { get; set; }
    public long? ParentAreaId { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}

public sealed class LegislativeDistrict
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}

public sealed class DistrictArea
{
    public long Id { get; set; }
    public long LegislativeDistrictId { get; set; }
    public long GeographicAreaId { get; set; }
    public required string RelationshipType { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public long? SourceObservationId { get; set; }
}

public sealed class ProjectLocation
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long? GeographicAreaId { get; set; }
    public long? LegislativeDistrictId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public required string LocationType { get; set; }
    public required string VerificationStatus { get; set; }
    public long SourceObservationId { get; set; }
    public string? Notes { get; set; }
}

public sealed class ExternalIdentifier
{
    public long Id { get; set; }
    public long DataSourceId { get; set; }
    public required string Namespace { get; set; }
    public required string ExternalValue { get; set; }
    public long? ProjectId { get; set; }
    public long? AgencyId { get; set; }
    public long? GeographicAreaId { get; set; }
    public long? LegislativeDistrictId { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}

public sealed class ProjectDocument
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long SourceDocumentId { get; set; }
    public required string RelationshipType { get; set; }
    public string? PageReference { get; set; }
    public long? SourceObservationId { get; set; }
}
