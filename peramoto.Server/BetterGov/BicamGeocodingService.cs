using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using peramoto.Server.Data;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.BetterGov;

public sealed class BicamGeocodingService(PeramotoDbContext db, NominatimClient client)
{
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        var locked = false;
        try
        {
            await using (var command = db.Database.GetDbConnection().CreateCommand())
            {
                command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource = N'peramoto:geocode:bicam:2027', @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @result;";
                var lockResult = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
                if (lockResult == -1) return false;
                if (lockResult < 0) throw new InvalidOperationException($"Could not acquire the geocoding lock: {lockResult}.");
                locked = true;
            }
            var fact = await (from item in db.BudgetFacts.AsNoTracking()
                              join version in db.BudgetVersions.AsNoTracking() on item.BudgetVersionId equals version.Id
                              join publication in db.DatasetPublications.AsNoTracking() on item.ImportBatchId equals publication.ActiveImportBatchId
                              join dataset in db.SourceDatasets.AsNoTracking() on publication.SourceDatasetId equals dataset.Id
                              join source in db.DataSources.AsNoTracking() on dataset.DataSourceId equals source.Id
                              where dataset.DatasetKey == BicamImportService.DatasetKey && dataset.FiscalYear == 2027 &&
                                    source.Name == BicamImportService.ProviderName && source.SourceType == "Independent" &&
                                    version.FiscalYear == 2027 && version.Stage == "Bicam" && item.FactKind == "Project" &&
                                    !db.GeocodeResults.Any(x => x.BudgetFactId == item.Id)
                              orderby item.Id
                              select new { item.Id, item.Title }).FirstOrDefaultAsync(cancellationToken);
            if (fact is null) return false;

            var query = fact.Title.Trim();
            if (query.Length is < 4 or > 500)
            {
                db.GeocodeResults.Add(new GeocodeResult { BudgetFactId = fact.Id, Status = "Unsupported", ProcessedAtUtc = DateTime.UtcNow });
                await db.SaveChangesAsync(cancellationToken);
                return true;
            }
            var providerUrl = client.BaseAddress.AbsoluteUri;
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(providerUrl + "\n" + query));
            var cached = await db.GeocodeResults.AsNoTracking().Where(x => x.QueryHash == hash && x.FetchedAtUtc > DateTime.UtcNow.AddDays(-30))
                .OrderByDescending(x => x.FetchedAtUtc).FirstOrDefaultAsync(cancellationToken);
            NominatimResult result;
            DateTime fetchedAt;
            if (cached is not null)
            {
                result = new NominatimResult(cached.ResponseBody!, cached.Latitude, cached.Longitude, cached.DisplayName,
                    cached.OsmType, cached.OsmId, cached.Category, cached.PlaceType);
                fetchedAt = cached.FetchedAtUtc!.Value;
            }
            else
            {
                result = await client.SearchAsync(query, cancellationToken);
                fetchedAt = DateTime.UtcNow;
            }
            db.GeocodeResults.Add(new GeocodeResult
            {
                BudgetFactId = fact.Id, Query = query, QueryHash = hash, ProviderUrl = providerUrl,
                Status = result.Latitude is null ? "NoMatch" : "Matched", ResponseBody = result.Body,
                FetchedAtUtc = fetchedAt, ProcessedAtUtc = DateTime.UtcNow,
                Latitude = result.Latitude, Longitude = result.Longitude, DisplayName = result.DisplayName,
                OsmType = result.OsmType, OsmId = result.OsmId, Category = result.Category, PlaceType = result.PlaceType
            });
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        finally
        {
            try
            {
                if (locked)
                {
                    await using var command = db.Database.GetDbConnection().CreateCommand();
                    command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_releaseapplock @Resource = N'peramoto:geocode:bicam:2027', @LockOwner = 'Session'; SELECT @result;";
                    var result = Convert.ToInt32(await command.ExecuteScalarAsync(CancellationToken.None));
                    if (result < 0) throw new InvalidOperationException($"Could not release the geocoding lock: {result}.");
                }
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }
}

public sealed class BicamGeocodingWorker(IServiceScopeFactory scopeFactory, ILogger<BicamGeocodingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromMinutes(1);
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var processed = await scope.ServiceProvider.GetRequiredService<BicamGeocodingService>().ProcessNextAsync(stoppingToken);
                delay = processed ? TimeSpan.FromSeconds(1) : TimeSpan.FromSeconds(30);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Bicam geocoding failed; retrying in one minute");
            }
            await Task.Delay(delay, stoppingToken);
        }
    }
}
