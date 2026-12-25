using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.Data.Configurations;

internal static class Mapping
{
    public static void Reference<TEntity, TPrincipal>(EntityTypeBuilder<TEntity> builder, string foreignKey)
        where TEntity : class where TPrincipal : class =>
        builder.HasOne<TPrincipal>().WithMany().HasForeignKey(foreignKey).OnDelete(DeleteBehavior.Restrict);
}

public sealed class DataSourceConfiguration : IEntityTypeConfiguration<DataSource>
{
    public void Configure(EntityTypeBuilder<DataSource> b)
    {
        b.ToTable("DataSources");
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.SourceType).HasMaxLength(30);
        b.Property(x => x.BaseUrl).HasMaxLength(2048);
        b.ToTable(t => t.HasCheckConstraint("CK_DataSources_SourceType", "[SourceType] IN ('Official', 'Independent', 'Citizen')"));
    }
}

public sealed class SourceDatasetConfiguration : IEntityTypeConfiguration<SourceDataset>
{
    public void Configure(EntityTypeBuilder<SourceDataset> b)
    {
        b.ToTable("SourceDatasets");
        b.Property(x => x.DatasetKey).HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.HasIndex(x => new { x.DataSourceId, x.DatasetKey, x.FiscalYear }).IsUnique().HasFilter(null);
        b.ToTable(t => t.HasCheckConstraint("CK_SourceDatasets_FiscalYear", "[FiscalYear] IS NULL OR [FiscalYear] BETWEEN 1900 AND 9999"));
        Mapping.Reference<SourceDataset, DataSource>(b, nameof(SourceDataset.DataSourceId));
    }
}

public sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> b)
    {
        b.ToTable("ImportBatches", t =>
        {
            t.HasCheckConstraint("CK_ImportBatches_Status", "[Status] IN ('Staging', 'Validated', 'Published', 'Unchanged', 'Failed')");
            t.HasCheckConstraint("CK_ImportBatches_Times", "[CompletedAtUtc] IS NULL OR [CompletedAtUtc] >= [StartedAtUtc]");
        });
        b.Property(x => x.Status).HasMaxLength(30);
        b.Property(x => x.SourceRevision).HasMaxLength(300);
        b.Property(x => x.NormalizerVersion).HasMaxLength(100);
        b.Property(x => x.Fingerprint).HasColumnType("binary(32)");
        b.HasAlternateKey(x => new { x.Id, x.SourceDatasetId });
        b.HasIndex(x => new { x.SourceDatasetId, x.Status, x.StartedAtUtc });
        Mapping.Reference<ImportBatch, SourceDataset>(b, nameof(ImportBatch.SourceDatasetId));
    }
}

public sealed class DatasetPublicationConfiguration : IEntityTypeConfiguration<DatasetPublication>
{
    public void Configure(EntityTypeBuilder<DatasetPublication> b)
    {
        b.ToTable("DatasetPublications", t => t.HasCheckConstraint("CK_DatasetPublications_Active", "([ActiveImportBatchId] IS NULL AND [PublishedAtUtc] IS NULL) OR ([ActiveImportBatchId] IS NOT NULL AND [PublishedAtUtc] IS NOT NULL)"));
        b.HasKey(x => x.SourceDatasetId);
        b.Property(x => x.SourceDatasetId).ValueGeneratedNever();
        Mapping.Reference<DatasetPublication, SourceDataset>(b, nameof(DatasetPublication.SourceDatasetId));
        b.HasOne<ImportBatch>().WithMany().HasForeignKey(x => new { x.ActiveImportBatchId, x.SourceDatasetId }).HasPrincipalKey(x => new { x.Id, x.SourceDatasetId }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RawResponseConfiguration : IEntityTypeConfiguration<RawResponse>
{
    public void Configure(EntityTypeBuilder<RawResponse> b)
    {
        b.ToTable("RawResponses", t => t.HasCheckConstraint("CK_RawResponses_Content", "([HttpStatus] = 304 AND [PriorRawResponseId] IS NOT NULL AND [Body] IS NULL) OR ([HttpStatus] >= 200 AND [HttpStatus] < 300 AND [Body] IS NOT NULL AND [ContentSha256] IS NOT NULL AND [PriorRawResponseId] IS NULL)"));
        b.Property(x => x.RequestUri).HasMaxLength(2048);
        b.Property(x => x.RequestKey).HasColumnType("binary(32)");
        b.Property(x => x.ContentType).HasMaxLength(200);
        b.Property(x => x.ETag).HasMaxLength(500);
        b.Property(x => x.ContentSha256).HasColumnType("binary(32)");
        b.HasIndex(x => new { x.ImportBatchId, x.RequestKey });
        Mapping.Reference<RawResponse, ImportBatch>(b, nameof(RawResponse.ImportBatchId));
        Mapping.Reference<RawResponse, RawResponse>(b, nameof(RawResponse.PriorRawResponseId));
    }
}

public sealed class SourceObservationConfiguration : IEntityTypeConfiguration<SourceObservation>
{
    public void Configure(EntityTypeBuilder<SourceObservation> b)
    {
        b.ToTable("SourceObservations");
        b.Property(x => x.RecordLocator).HasMaxLength(1000);
        b.Property(x => x.ExternalId).HasMaxLength(500);
        b.Property(x => x.RecordKind).HasMaxLength(50);
        Mapping.Reference<SourceObservation, RawResponse>(b, nameof(SourceObservation.RawResponseId));
    }
}

public sealed class SourceDocumentConfiguration : IEntityTypeConfiguration<SourceDocument>
{
    public void Configure(EntityTypeBuilder<SourceDocument> b)
    {
        b.ToTable("SourceDocuments");
        b.Property(x => x.Title).HasMaxLength(500);
        b.Property(x => x.DocumentType).HasMaxLength(100);
        b.Property(x => x.Publisher).HasMaxLength(300);
        b.Property(x => x.OfficialUrl).HasMaxLength(2048);
        b.Property(x => x.AccessUrl).HasMaxLength(2048);
        b.Property(x => x.ContentSha256).HasColumnType("binary(32)");
        Mapping.Reference<SourceDocument, DataSource>(b, nameof(SourceDocument.DataSourceId));
    }
}

public sealed class FactEvidenceConfiguration : IEntityTypeConfiguration<FactEvidence>
{
    public void Configure(EntityTypeBuilder<FactEvidence> b)
    {
        b.ToTable("FactEvidence");
        b.Property(x => x.PageReference).HasMaxLength(100);
        b.Property(x => x.FieldLocator).HasMaxLength(500);
        b.Property(x => x.EvidenceRole).HasMaxLength(50);
        Mapping.Reference<FactEvidence, BudgetFact>(b, nameof(FactEvidence.BudgetFactId));
        Mapping.Reference<FactEvidence, SourceObservation>(b, nameof(FactEvidence.SourceObservationId));
        Mapping.Reference<FactEvidence, SourceDocument>(b, nameof(FactEvidence.SourceDocumentId));
    }
}

public sealed class DataSyncHistoryConfiguration : IEntityTypeConfiguration<DataSyncHistory>
{
    public void Configure(EntityTypeBuilder<DataSyncHistory> b)
    {
        b.ToTable("DataSyncHistory", t => t.HasCheckConstraint("CK_DataSyncHistory_Times", "[FinishedAtUtc] IS NULL OR [FinishedAtUtc] >= [StartedAtUtc]"));
        b.Property(x => x.Outcome).HasMaxLength(30);
        b.HasIndex(x => new { x.SourceDatasetId, x.StartedAtUtc });
        Mapping.Reference<DataSyncHistory, SourceDataset>(b, nameof(DataSyncHistory.SourceDatasetId));
        b.HasOne<ImportBatch>().WithMany().HasForeignKey(x => new { x.ImportBatchId, x.SourceDatasetId }).HasPrincipalKey(x => new { x.Id, x.SourceDatasetId }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DatasetCoverageConfiguration : IEntityTypeConfiguration<DatasetCoverage>
{
    public void Configure(EntityTypeBuilder<DatasetCoverage> b)
    {
        b.ToTable("DatasetCoverage");
        b.Property(x => x.Completeness).HasMaxLength(30);
        Mapping.Reference<DatasetCoverage, ImportBatch>(b, nameof(DatasetCoverage.ImportBatchId));
        Mapping.Reference<DatasetCoverage, BudgetVersion>(b, nameof(DatasetCoverage.BudgetVersionId));
    }
}
