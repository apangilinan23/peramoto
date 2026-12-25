using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.Data.Configurations;

public sealed class GeocodeResultConfiguration : IEntityTypeConfiguration<GeocodeResult>
{
    public void Configure(EntityTypeBuilder<GeocodeResult> b)
    {
        b.ToTable("GeocodeResult", t =>
        {
            t.HasCheckConstraint("CK_GeocodeResult_Status", "[Status] IN ('Matched', 'NoMatch', 'Unsupported')");
            t.HasCheckConstraint("CK_GeocodeResult_Coordinates", "([Status] = 'Matched' AND [Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180) OR ([Status] IN ('NoMatch', 'Unsupported') AND [Latitude] IS NULL AND [Longitude] IS NULL)");
            t.HasCheckConstraint("CK_GeocodeResult_Evidence", "([Status] = 'Unsupported' AND [Query] IS NULL AND [QueryHash] IS NULL AND [ProviderUrl] IS NULL AND [ResponseBody] IS NULL AND [FetchedAtUtc] IS NULL) OR ([Status] IN ('Matched', 'NoMatch') AND [Query] IS NOT NULL AND [QueryHash] IS NOT NULL AND [ProviderUrl] IS NOT NULL AND [ResponseBody] IS NOT NULL AND [FetchedAtUtc] IS NOT NULL)");
        });
        b.Property(x => x.Query).HasMaxLength(500);
        b.Property(x => x.QueryHash).HasColumnType("binary(32)");
        b.Property(x => x.Status).HasMaxLength(20);
        b.Property(x => x.ProviderUrl).HasMaxLength(2048);
        b.Property(x => x.Latitude).HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasPrecision(9, 6);
        b.Property(x => x.DisplayName).HasMaxLength(2000);
        b.Property(x => x.OsmType).HasMaxLength(20);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.PlaceType).HasMaxLength(100);
        b.HasIndex(x => x.BudgetFactId).IsUnique();
        b.HasIndex(x => new { x.QueryHash, x.FetchedAtUtc }).HasFilter("[QueryHash] IS NOT NULL");
        b.HasIndex(x => new { x.Status, x.Latitude, x.Longitude }).HasFilter("[Latitude] IS NOT NULL AND [Longitude] IS NOT NULL");
        Mapping.Reference<GeocodeResult, BudgetFact>(b, nameof(GeocodeResult.BudgetFactId));
    }
}
