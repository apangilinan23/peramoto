using Microsoft.EntityFrameworkCore;
using peramoto.Server.BetterGov;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Data.Repositories;

public sealed class BicamSnapshotRepository(PeramotoDbContext db) : IBicamSnapshotRepository
{
    public async Task<BicamSnapshotData> GetAsync(CancellationToken cancellationToken)
    {
        var dataset = await (from item in db.SourceDatasets.AsNoTracking()
                             join source in db.DataSources.AsNoTracking() on item.DataSourceId equals source.Id
                             where source.Name == BicamImportService.ProviderName && source.SourceType == "Independent" &&
                                   item.DatasetKey == BicamImportService.DatasetKey && item.FiscalYear == BicamRules.FiscalYear
                             select item.Id).SingleOrDefaultAsync(cancellationToken);
        if (dataset == 0) return new(null, null, null, null);
        var publication = await db.DatasetPublications.AsNoTracking().SingleOrDefaultAsync(x => x.SourceDatasetId == dataset, cancellationToken);
        var last = await db.DataSyncHistory.AsNoTracking().Where(x => x.SourceDatasetId == dataset)
            .OrderByDescending(x => x.StartedAtUtc).FirstOrDefaultAsync(cancellationToken);
        return new(publication?.ActiveImportBatchId, publication?.PublishedAtUtc, last?.FinishedAtUtc, last?.Outcome);
    }

    public Task<byte[]?> GetOverviewBodyAsync(long batchId, CancellationToken cancellationToken) =>
        db.RawResponses.AsNoTracking()
            .Where(x => x.ImportBatchId == batchId && x.RequestUri == BicamImportService.OverviewUrl && x.HttpStatus == 200)
            .OrderBy(x => x.Id).Select(x => x.Body).FirstOrDefaultAsync(cancellationToken);
}
