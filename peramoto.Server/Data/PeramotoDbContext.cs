using Microsoft.EntityFrameworkCore;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.Data;

public sealed class PeramotoDbContext(DbContextOptions<PeramotoDbContext> options) : DbContext(options)
{
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<SourceDataset> SourceDatasets => Set<SourceDataset>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<DatasetPublication> DatasetPublications => Set<DatasetPublication>();
    public DbSet<RawResponse> RawResponses => Set<RawResponse>();
    public DbSet<SourceObservation> SourceObservations => Set<SourceObservation>();
    public DbSet<SourceDocument> SourceDocuments => Set<SourceDocument>();
    public DbSet<FactEvidence> FactEvidence => Set<FactEvidence>();
    public DbSet<DataSyncHistory> DataSyncHistory => Set<DataSyncHistory>();
    public DbSet<DatasetCoverage> DatasetCoverage => Set<DatasetCoverage>();
    public DbSet<BudgetVersion> BudgetVersions => Set<BudgetVersion>();
    public DbSet<BudgetFact> BudgetFacts => Set<BudgetFact>();
    public DbSet<GeocodeResult> GeocodeResults => Set<GeocodeResult>();
    public DbSet<FactAgency> FactAgencies => Set<FactAgency>();
    public DbSet<FactProjectLink> FactProjectLinks => Set<FactProjectLink>();
    public DbSet<FactMatchReview> FactMatchReviews => Set<FactMatchReview>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectCategory> ProjectCategories => Set<ProjectCategory>();
    public DbSet<Agency> Agencies => Set<Agency>();
    public DbSet<ProjectAgency> ProjectAgencies => Set<ProjectAgency>();
    public DbSet<GeographicArea> GeographicAreas => Set<GeographicArea>();
    public DbSet<LegislativeDistrict> LegislativeDistricts => Set<LegislativeDistrict>();
    public DbSet<DistrictArea> DistrictAreas => Set<DistrictArea>();
    public DbSet<ProjectLocation> ProjectLocations => Set<ProjectLocation>();
    public DbSet<ExternalIdentifier> ExternalIdentifiers => Set<ExternalIdentifier>();
    public DbSet<ProjectDocument> ProjectDocuments => Set<ProjectDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PeramotoDbContext).Assembly);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            entityType.SetTableName(entityType.ClrType.Name);
    }
}
