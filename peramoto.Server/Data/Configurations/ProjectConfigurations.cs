using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.Data.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b)
    {
        b.ToTable("Projects");
        b.Property(x => x.CanonicalName).HasMaxLength(1000);
        b.Property(x => x.IdentityStatus).HasMaxLength(30);
        b.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        Mapping.Reference<Project, ProjectCategory>(b, nameof(Project.ProjectCategoryId));
    }
}

public sealed class ProjectCategoryConfiguration : IEntityTypeConfiguration<ProjectCategory>
{
    public void Configure(EntityTypeBuilder<ProjectCategory> b)
    {
        b.ToTable("ProjectCategories", t => t.HasCheckConstraint("CK_ProjectCategories_Parent", "[ParentCategoryId] IS NULL OR [ParentCategoryId] <> [Id]"));
        b.Property(x => x.Name).HasMaxLength(200);
        Mapping.Reference<ProjectCategory, ProjectCategory>(b, nameof(ProjectCategory.ParentCategoryId));
    }
}

public sealed class AgencyConfiguration : IEntityTypeConfiguration<Agency>
{
    public void Configure(EntityTypeBuilder<Agency> b)
    {
        b.ToTable("Agencies", t =>
        {
            t.HasCheckConstraint("CK_Agencies_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
            t.HasCheckConstraint("CK_Agencies_Parent", "[ParentAgencyId] IS NULL OR [ParentAgencyId] <> [Id]");
        });
        b.Property(x => x.Name).HasMaxLength(500);
        b.Property(x => x.AgencyType).HasMaxLength(50);
        Mapping.Reference<Agency, Agency>(b, nameof(Agency.ParentAgencyId));
    }
}

public sealed class ProjectAgencyConfiguration : IEntityTypeConfiguration<ProjectAgency>
{
    public void Configure(EntityTypeBuilder<ProjectAgency> b)
    {
        b.ToTable("ProjectAgencies", t => t.HasCheckConstraint("CK_ProjectAgencies_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]"));
        b.Property(x => x.Role).HasMaxLength(50);
        b.HasIndex(x => new { x.ProjectId, x.AgencyId });
        Mapping.Reference<ProjectAgency, Project>(b, nameof(ProjectAgency.ProjectId));
        Mapping.Reference<ProjectAgency, Agency>(b, nameof(ProjectAgency.AgencyId));
        Mapping.Reference<ProjectAgency, SourceObservation>(b, nameof(ProjectAgency.SourceObservationId));
    }
}

public sealed class GeographicAreaConfiguration : IEntityTypeConfiguration<GeographicArea>
{
    public void Configure(EntityTypeBuilder<GeographicArea> b)
    {
        b.ToTable("GeographicAreas", t =>
        {
            t.HasCheckConstraint("CK_GeographicAreas_Type", "[AreaType] IN ('Region', 'Province', 'Municipality', 'City')");
            t.HasCheckConstraint("CK_GeographicAreas_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
            t.HasCheckConstraint("CK_GeographicAreas_Parent", "[ParentAreaId] IS NULL OR [ParentAreaId] <> [Id]");
        });
        b.Property(x => x.AreaType).HasMaxLength(30);
        b.Property(x => x.Name).HasMaxLength(300);
        b.HasIndex(x => new { x.ParentAreaId, x.AreaType, x.Name });
        Mapping.Reference<GeographicArea, GeographicArea>(b, nameof(GeographicArea.ParentAreaId));
    }
}

public sealed class LegislativeDistrictConfiguration : IEntityTypeConfiguration<LegislativeDistrict>
{
    public void Configure(EntityTypeBuilder<LegislativeDistrict> b)
    {
        b.ToTable("LegislativeDistricts", t => t.HasCheckConstraint("CK_LegislativeDistricts_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]"));
        b.Property(x => x.Name).HasMaxLength(300);
    }
}

public sealed class DistrictAreaConfiguration : IEntityTypeConfiguration<DistrictArea>
{
    public void Configure(EntityTypeBuilder<DistrictArea> b)
    {
        b.ToTable("DistrictAreas", t => t.HasCheckConstraint("CK_DistrictAreas_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]"));
        b.Property(x => x.RelationshipType).HasMaxLength(30);
        Mapping.Reference<DistrictArea, LegislativeDistrict>(b, nameof(DistrictArea.LegislativeDistrictId));
        Mapping.Reference<DistrictArea, GeographicArea>(b, nameof(DistrictArea.GeographicAreaId));
        Mapping.Reference<DistrictArea, SourceObservation>(b, nameof(DistrictArea.SourceObservationId));
    }
}

public sealed class ProjectLocationConfiguration : IEntityTypeConfiguration<ProjectLocation>
{
    public void Configure(EntityTypeBuilder<ProjectLocation> b)
    {
        b.ToTable("ProjectLocations", t =>
        {
            t.HasCheckConstraint("CK_ProjectLocations_Coordinates", "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180)");
            t.HasCheckConstraint("CK_ProjectLocations_Location", "[GeographicAreaId] IS NOT NULL OR [LegislativeDistrictId] IS NOT NULL OR [Latitude] IS NOT NULL");
        });
        b.Property(x => x.Latitude).HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasPrecision(9, 6);
        b.Property(x => x.LocationType).HasMaxLength(30);
        b.Property(x => x.VerificationStatus).HasMaxLength(30);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasIndex(x => x.GeographicAreaId).HasFilter("[GeographicAreaId] IS NOT NULL");
        b.HasIndex(x => x.LegislativeDistrictId).HasFilter("[LegislativeDistrictId] IS NOT NULL");
        b.HasIndex(x => new { x.VerificationStatus, x.Latitude, x.Longitude }).HasFilter("[Latitude] IS NOT NULL AND [Longitude] IS NOT NULL");
        Mapping.Reference<ProjectLocation, Project>(b, nameof(ProjectLocation.ProjectId));
        Mapping.Reference<ProjectLocation, GeographicArea>(b, nameof(ProjectLocation.GeographicAreaId));
        Mapping.Reference<ProjectLocation, LegislativeDistrict>(b, nameof(ProjectLocation.LegislativeDistrictId));
        Mapping.Reference<ProjectLocation, SourceObservation>(b, nameof(ProjectLocation.SourceObservationId));
    }
}

public sealed class ExternalIdentifierConfiguration : IEntityTypeConfiguration<ExternalIdentifier>
{
    public void Configure(EntityTypeBuilder<ExternalIdentifier> b)
    {
        b.ToTable("ExternalIdentifiers", t =>
        {
            t.HasCheckConstraint("CK_ExternalIdentifiers_Target", "(CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [AgencyId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [GeographicAreaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [LegislativeDistrictId] IS NULL THEN 0 ELSE 1 END) = 1");
            t.HasCheckConstraint("CK_ExternalIdentifiers_Dates", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom] <= [ValidTo]");
        });
        b.Property(x => x.Namespace).HasMaxLength(200);
        b.Property(x => x.ExternalValue).HasMaxLength(500);
        b.HasIndex(x => new { x.DataSourceId, x.Namespace, x.ExternalValue });
        Mapping.Reference<ExternalIdentifier, DataSource>(b, nameof(ExternalIdentifier.DataSourceId));
        Mapping.Reference<ExternalIdentifier, Project>(b, nameof(ExternalIdentifier.ProjectId));
        Mapping.Reference<ExternalIdentifier, Agency>(b, nameof(ExternalIdentifier.AgencyId));
        Mapping.Reference<ExternalIdentifier, GeographicArea>(b, nameof(ExternalIdentifier.GeographicAreaId));
        Mapping.Reference<ExternalIdentifier, LegislativeDistrict>(b, nameof(ExternalIdentifier.LegislativeDistrictId));
    }
}

public sealed class ProjectDocumentConfiguration : IEntityTypeConfiguration<ProjectDocument>
{
    public void Configure(EntityTypeBuilder<ProjectDocument> b)
    {
        b.ToTable("ProjectDocuments");
        b.Property(x => x.RelationshipType).HasMaxLength(50);
        b.Property(x => x.PageReference).HasMaxLength(100);
        b.HasIndex(x => new { x.ProjectId, x.SourceDocumentId });
        Mapping.Reference<ProjectDocument, Project>(b, nameof(ProjectDocument.ProjectId));
        Mapping.Reference<ProjectDocument, SourceDocument>(b, nameof(ProjectDocument.SourceDocumentId));
        Mapping.Reference<ProjectDocument, SourceObservation>(b, nameof(ProjectDocument.SourceObservationId));
    }
}
