using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.Data.Configurations;

public sealed class BudgetVersionConfiguration : IEntityTypeConfiguration<BudgetVersion>
{
    public void Configure(EntityTypeBuilder<BudgetVersion> b)
    {
        b.ToTable("BudgetVersions", t =>
        {
            t.HasCheckConstraint("CK_BudgetVersions_FiscalYear", "[FiscalYear] BETWEEN 1900 AND 9999");
            t.HasCheckConstraint("CK_BudgetVersions_Stage", "[Stage] IN ('NEP', 'House', 'Senate', 'Bicam', 'GAA')");
        });
        b.Property(x => x.Stage).HasMaxLength(20);
        b.Property(x => x.Reading).HasMaxLength(50);
        b.Property(x => x.Status).HasMaxLength(30);
        b.Property(x => x.Label).HasMaxLength(200);
        b.HasIndex(x => new { x.FiscalYear, x.Stage, x.Reading }).IsUnique();
    }
}

public sealed class BudgetFactConfiguration : IEntityTypeConfiguration<BudgetFact>
{
    public void Configure(EntityTypeBuilder<BudgetFact> b)
    {
        b.ToTable("BudgetFacts", t =>
        {
            t.HasCheckConstraint("CK_BudgetFacts_AmountState", "([AmountState] = 'Known' AND [Amount] IS NOT NULL) OR ([AmountState] IN ('Absent', 'Unknown') AND [Amount] IS NULL)");
            t.HasCheckConstraint("CK_BudgetFacts_Currency", "[CurrencyCode] = 'PHP'");
            t.HasCheckConstraint("CK_BudgetFacts_Parent", "[ParentBudgetFactId] IS NULL OR [ParentBudgetFactId] <> [Id]");
        });
        b.Property(x => x.FactKind).HasMaxLength(30);
        b.Property(x => x.Title).HasColumnType("nvarchar(max)");
        b.Property(x => x.Amount).HasPrecision(20, 2);
        b.Property(x => x.AmountState).HasMaxLength(30);
        b.Property(x => x.CurrencyCode).HasColumnType("char(3)");
        b.Property(x => x.AppropriationScope).HasMaxLength(50);
        b.HasAlternateKey(x => new { x.Id, x.ImportBatchId, x.BudgetVersionId });
        b.HasIndex(x => new { x.ImportBatchId, x.BudgetVersionId, x.FactKind }).IncludeProperties(x => new { x.Amount, x.ParentBudgetFactId });
        Mapping.Reference<BudgetFact, ImportBatch>(b, nameof(BudgetFact.ImportBatchId));
        Mapping.Reference<BudgetFact, BudgetVersion>(b, nameof(BudgetFact.BudgetVersionId));
        Mapping.Reference<BudgetFact, SourceObservation>(b, nameof(BudgetFact.SourceObservationId));
        b.HasOne<BudgetFact>().WithMany().HasForeignKey(x => new { x.ParentBudgetFactId, x.ImportBatchId, x.BudgetVersionId }).HasPrincipalKey(x => new { x.Id, x.ImportBatchId, x.BudgetVersionId }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class FactAgencyConfiguration : IEntityTypeConfiguration<FactAgency>
{
    public void Configure(EntityTypeBuilder<FactAgency> b)
    {
        b.ToTable("FactAgencies");
        b.Property(x => x.Role).HasMaxLength(50);
        b.Property(x => x.AttributedAmount).HasPrecision(20, 2);
        b.Property(x => x.AttributionMethod).HasMaxLength(50);
        b.HasIndex(x => new { x.AgencyId, x.BudgetFactId });
        Mapping.Reference<FactAgency, BudgetFact>(b, nameof(FactAgency.BudgetFactId));
        Mapping.Reference<FactAgency, Agency>(b, nameof(FactAgency.AgencyId));
        Mapping.Reference<FactAgency, SourceObservation>(b, nameof(FactAgency.SourceObservationId));
    }
}

public sealed class FactProjectLinkConfiguration : IEntityTypeConfiguration<FactProjectLink>
{
    public void Configure(EntityTypeBuilder<FactProjectLink> b)
    {
        b.ToTable("FactProjectLinks", t => t.HasCheckConstraint("CK_FactProjectLinks_Confidence", "[Confidence] IS NULL OR [Confidence] BETWEEN 0 AND 1"));
        b.Property(x => x.RelationshipType).HasMaxLength(30);
        b.Property(x => x.DecisionStatus).HasMaxLength(30);
        b.Property(x => x.MatchMethod).HasMaxLength(100);
        b.Property(x => x.Confidence).HasPrecision(5, 4);
        b.HasIndex(x => new { x.ProjectId, x.DecisionStatus, x.BudgetFactId });
        b.HasIndex(x => new { x.BudgetFactId, x.DecisionStatus, x.ProjectId });
        Mapping.Reference<FactProjectLink, BudgetFact>(b, nameof(FactProjectLink.BudgetFactId));
        Mapping.Reference<FactProjectLink, Project>(b, nameof(FactProjectLink.ProjectId));
        Mapping.Reference<FactProjectLink, SourceObservation>(b, nameof(FactProjectLink.SourceObservationId));
    }
}

public sealed class FactMatchReviewConfiguration : IEntityTypeConfiguration<FactMatchReview>
{
    public void Configure(EntityTypeBuilder<FactMatchReview> b)
    {
        b.ToTable("FactMatchReviews");
        b.Property(x => x.Decision).HasMaxLength(30);
        b.Property(x => x.ReviewerReference).HasMaxLength(200);
        Mapping.Reference<FactMatchReview, FactProjectLink>(b, nameof(FactMatchReview.FactProjectLinkId));
    }
}
