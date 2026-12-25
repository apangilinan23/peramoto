using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using peramoto.Server.Data;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.BetterGov;

public sealed class BicamImportService(
    PeramotoDbContext db,
    BicamDataService client,
    ILogger<BicamImportService> logger)
{
    public const string DatasetKey = "bicam/2027";
    public const string ProviderName = "BetterGov.PH";
    public const string OverviewUrl = "https://budget.bettergov.ph/api/v1/bicam/2027";
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan FailedCheckInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FullSweepInterval = TimeSpan.FromHours(24);
    private const int PageSize = 1000;

    public async Task SynchronizeIfDueAsync(CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        var locked = false;
        try
        {
            locked = await AcquireLockAsync(cancellationToken);
            if (!locked) return;
            await SynchronizeLockedAsync(cancellationToken);
        }
        finally
        {
            if (locked)
            {
                try { await ReleaseLockAsync(CancellationToken.None); }
                catch (Exception ex) { logger.LogError(ex, "Could not release Bicam synchronization lock"); }
            }
            await db.Database.CloseConnectionAsync();
        }
    }

    private async Task<bool> AcquireLockAsync(CancellationToken cancellationToken)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource = N'peramoto:bicam:2027', @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @result;";
        var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        if (result == -1) return false;
        if (result < 0) throw new InvalidOperationException($"Could not acquire Bicam synchronization lock: {result}.");
        return true;
    }

    private async Task ReleaseLockAsync(CancellationToken cancellationToken)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_releaseapplock @Resource = N'peramoto:bicam:2027', @LockOwner = 'Session'; SELECT @result;";
        var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        if (result < 0) throw new InvalidOperationException($"Could not release Bicam synchronization lock: {result}.");
    }

    private async Task SynchronizeLockedAsync(CancellationToken cancellationToken)
    {
        var source = await db.DataSources.SingleOrDefaultAsync(x => x.Name == ProviderName && x.SourceType == "Independent", cancellationToken);
        if (source is null)
        {
            source = new DataSource { Name = ProviderName, SourceType = "Independent", BaseUrl = "https://budget.bettergov.ph", Attribution = "BetterGov.PH is an independent data provider." };
            db.DataSources.Add(source);
            await db.SaveChangesAsync(cancellationToken);
        }
        var dataset = await db.SourceDatasets.SingleOrDefaultAsync(x => x.DataSourceId == source.Id && x.DatasetKey == DatasetKey && x.FiscalYear == 2027, cancellationToken);
        if (dataset is null)
        {
            dataset = new SourceDataset { DataSourceId = source.Id, DatasetKey = DatasetKey, FiscalYear = 2027, Description = "FY2027 bicameral report and source comparisons" };
            db.SourceDatasets.Add(dataset);
            await db.SaveChangesAsync(cancellationToken);
        }

        var now = DateTime.UtcNow;
        var abandoned = await db.ImportBatches.Where(x => x.SourceDatasetId == dataset.Id && x.Status == "Staging").ToListAsync(cancellationToken);
        foreach (var old in abandoned)
        {
            old.Status = "Failed";
            old.CompletedAtUtc = now;
            old.FailureSummary = "Synchronization was interrupted before publication.";
        }
        var unfinished = await db.DataSyncHistory.Where(x => x.SourceDatasetId == dataset.Id && x.FinishedAtUtc == null).ToListAsync(cancellationToken);
        foreach (var old in unfinished)
        {
            old.Outcome = "Failed";
            old.FinishedAtUtc = now;
            old.Details = "Synchronization was interrupted before completion.";
        }
        await db.SaveChangesAsync(cancellationToken);

        var publication = await db.DatasetPublications.SingleOrDefaultAsync(x => x.SourceDatasetId == dataset.Id, cancellationToken);
        var latestCheck = await db.DataSyncHistory.Where(x => x.SourceDatasetId == dataset.Id && x.FinishedAtUtc != null)
            .OrderByDescending(x => x.FinishedAtUtc).FirstOrDefaultAsync(cancellationToken);
        var interval = latestCheck?.Outcome == "Failed" ? FailedCheckInterval : CheckInterval;
        if (latestCheck?.FinishedAtUtc is { } finished && now - finished < interval) return;

        var batch = new ImportBatch { SourceDatasetId = dataset.Id, Status = "Staging", StartedAtUtc = now, NormalizerVersion = "bicam-2027-v1" };
        var history = new DataSyncHistory { SourceDatasetId = dataset.Id, StartedAtUtc = now, Outcome = "InProgress" };
        db.ImportBatches.Add(batch);
        await db.SaveChangesAsync(cancellationToken);
        history.ImportBatchId = batch.Id;
        db.DataSyncHistory.Add(history);
        await db.SaveChangesAsync(cancellationToken);
        var batchId = batch.Id;
        var historyId = history.Id;

        try
        {
            var previous = publication?.ActiveImportBatchId is { } activeId
                ? await db.RawResponses.AsNoTracking().Where(x => x.ImportBatchId == activeId && x.RequestUri == OverviewUrl && x.HttpStatus == 200)
                    .OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken)
                : null;
            var forceFull = publication?.PublishedAtUtc is null || now - publication.PublishedAtUtc.Value >= FullSweepInterval;
            var validators = previous is null || forceFull ? null : new BicamValidators(previous.ETag, previous.LastModifiedUtc is null ? null : new DateTimeOffset(DateTime.SpecifyKind(previous.LastModifiedUtc.Value, DateTimeKind.Utc)));
            var overview = await client.GetOverviewAsync(validators, cancellationToken);
            var unchanged = overview.StatusCode == 304 || (overview.ContentSha256 is not null && previous?.ContentSha256 is not null && overview.ContentSha256.SequenceEqual(previous.ContentSha256));
            if (!forceFull && previous is not null && unchanged)
            {
                await StoreResponseAsync(batchId, overview, overview.StatusCode == 304 ? previous.Id : null, cancellationToken);
                batch.Status = "Unchanged";
                batch.CompletedAtUtc = DateTime.UtcNow;
                history.Outcome = "Unchanged";
                history.FinishedAtUtc = batch.CompletedAtUtc;
                await db.SaveChangesAsync(cancellationToken);
                return;
            }
            if (overview.Envelope is null || overview.RawBody is null) throw new InvalidDataException("Full Bicam import requires an overview body.");
            await StoreResponseAsync(batchId, overview, null, cancellationToken);
            var departments = overview.Envelope.Data.Departments;
            if (departments.Count == 0 || departments.Any(x => x is null || string.IsNullOrWhiteSpace(x.Id)) || departments.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != departments.Count)
                throw new InvalidDataException("Bicam overview has missing or duplicate departments.");
            if (departments.Any(x => x.Additional is not null && x.Additional.TryGetValue("posting_delayed", out var delayed) && delayed.ValueKind == System.Text.Json.JsonValueKind.True))
                throw new InvalidDataException("BetterGov indicates that one or more departments are delayed.");

            var versions = await EnsureVersionsAsync(cancellationToken);
            foreach (var department in departments)
                await ImportDepartmentAsync(batchId, department.Id, versions, cancellationToken);

            var end = await client.GetOverviewAsync(cancellationToken: cancellationToken);
            await StoreResponseAsync(batchId, end, null, cancellationToken);
            if (end.ContentSha256 is null || overview.ContentSha256 is null || !end.ContentSha256.SequenceEqual(overview.ContentSha256))
                throw new InvalidDataException("Bicam overview changed during import; the snapshot was not published.");
            db.DatasetCoverage.Add(new DatasetCoverage
            {
                ImportBatchId = batchId,
                ScopeDescription = "FY2027 Bicam API departments and their published budget lines and project rows, with NEP, House and Senate comparisons.",
                Completeness = "Complete",
                Limitations = "BetterGov does not promise a dataset-wide snapshot token. Source project pairings may be provisional; lines and project rows may overlap and must not be summed together."
            });
            var currentBatch = await db.ImportBatches.SingleAsync(x => x.Id == batchId, cancellationToken);
            var currentHistory = await db.DataSyncHistory.SingleAsync(x => x.Id == historyId, cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            var currentPublication = await db.DatasetPublications.SingleOrDefaultAsync(x => x.SourceDatasetId == dataset.Id, cancellationToken);
            if (currentPublication is null)
            {
                currentPublication = new DatasetPublication { SourceDatasetId = dataset.Id };
                db.DatasetPublications.Add(currentPublication);
            }
            var completed = DateTime.UtcNow;
            currentBatch.Status = "Published";
            currentBatch.CompletedAtUtc = completed;
            currentBatch.Fingerprint = overview.ContentSha256;
            currentPublication.ActiveImportBatchId = batchId;
            currentPublication.PublishedAtUtc = completed;
            currentHistory.Outcome = "Published";
            currentHistory.FinishedAtUtc = completed;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Published Bicam batch {BatchId} with {DepartmentCount} departments", batchId, departments.Count);
        }
        catch (Exception ex)
        {
            db.ChangeTracker.Clear();
            try
            {
                var published = await db.DatasetPublications.AsNoTracking().AnyAsync(
                    x => x.SourceDatasetId == dataset.Id && x.ActiveImportBatchId == batchId, CancellationToken.None);
                if (published)
                {
                    logger.LogWarning(ex, "Bicam batch {BatchId} was published despite an error during synchronization", batchId);
                }
                else
                {
                    if (ex is BicamInvalidPayloadException invalid)
                        await StoreResponseAsync(batchId, invalid.Response, null, CancellationToken.None);
                    var failedBatch = await db.ImportBatches.SingleAsync(x => x.Id == batchId, CancellationToken.None);
                    var failedHistory = await db.DataSyncHistory.SingleAsync(x => x.Id == historyId, CancellationToken.None);
                    failedBatch.Status = "Failed";
                    failedBatch.CompletedAtUtc = DateTime.UtcNow;
                    failedBatch.FailureSummary = ex.Message.Length <= 2000 ? ex.Message : ex.Message[..2000];
                    failedHistory.Outcome = "Failed";
                    failedHistory.FinishedAtUtc = failedBatch.CompletedAtUtc;
                    failedHistory.Details = failedBatch.FailureSummary;
                    await db.SaveChangesAsync(CancellationToken.None);
                }
            }
            catch (Exception recordError)
            {
                logger.LogError(recordError, "Could not record failure for Bicam batch {BatchId}", batchId);
            }
            throw;
        }
    }

    private async Task<Dictionary<string, long>> EnsureVersionsAsync(CancellationToken cancellationToken)
    {
        var definitions = new[] { ("NEP", "", "Proposed"), ("House", "Third", "Approved"), ("Senate", "Third", "Approved"), ("Bicam", "", "Ratified") };
        var result = new Dictionary<string, long>();
        foreach (var (stage, reading, status) in definitions)
        {
            var version = await db.BudgetVersions.SingleOrDefaultAsync(x => x.FiscalYear == 2027 && x.Stage == stage && x.Reading == reading, cancellationToken);
            if (version is null)
            {
                version = new BudgetVersion { FiscalYear = 2027, Stage = stage, Reading = reading, Status = status, Label = $"FY2027 {stage}" };
                db.BudgetVersions.Add(version);
                await db.SaveChangesAsync(cancellationToken);
            }
            result.Add(stage, version.Id);
        }
        return result;
    }

    private async Task ImportDepartmentAsync(long batchId, string departmentId, IReadOnlyDictionary<string, long> versions, CancellationToken cancellationToken)
    {
        string? cursor = null;
        var pagination = new BicamDepartmentPagination(departmentId);
        var factsBySource = new Dictionary<(string Id, string Stage), long>();
        var parents = new List<(long FactId, string ParentId, string Stage)>();
        do
        {
            await Task.Delay(TimeSpan.FromMilliseconds(150), cancellationToken);
            var response = await client.GetDepartmentAsync(departmentId, new BicamDepartmentQuery(Limit: PageSize, Cursor: cursor), cancellationToken: cancellationToken);
            var envelope = response.Envelope ?? throw new InvalidDataException("Department response was empty.");
            var page = envelope.Data;
            var raw = await StoreResponseAsync(batchId, response, null, cancellationToken);
            pagination.Add(page, envelope.NextCursor);
            var observations = new List<SourceObservation>(page.Rows.Count);
            for (var i = 0; i < page.Rows.Count; i++)
            {
                var row = page.Rows[i];
                observations.Add(new SourceObservation { RawResponseId = raw.Id, RecordLocator = $"/data/rows/{i}", ExternalId = row.Id, RecordKind = row.Kind, ObservedAtUtc = DateTime.UtcNow });
            }
            db.SourceObservations.AddRange(observations);
            await db.SaveChangesAsync(cancellationToken);
            var inserted = new List<(BudgetFact Fact, BicamRow Row, string Stage)>();
            for (var i = 0; i < page.Rows.Count; i++)
            {
                var row = page.Rows[i];
                var title = row.Title ?? row.Headings?.LastOrDefault() ?? row.Id;
                foreach (var (stage, amount) in new[] { ("NEP", row.NepPhp), ("House", row.HousePhp), ("Senate", row.SenatePhp), ("Bicam", row.BicamPhp) })
                {
                    var fact = new BudgetFact { ImportBatchId = batchId, BudgetVersionId = versions[stage], SourceObservationId = observations[i].Id, FactKind = row.Kind == "project" ? "Project" : "Line", Title = title, Amount = amount, AmountState = amount.HasValue ? "Known" : "Unknown", CurrencyCode = "PHP" };
                    db.BudgetFacts.Add(fact);
                    inserted.Add((fact, row, stage));
                }
            }
            await db.SaveChangesAsync(cancellationToken);
            foreach (var (fact, row, stage) in inserted)
            {
                factsBySource.Add((row.Id, stage), fact.Id);
                if (row.ParentId is not null) parents.Add((fact.Id, row.ParentId, stage));
            }
            db.ChangeTracker.Clear();
            cursor = envelope.NextCursor;
        } while (cursor is not null);
        var missingParents = 0;
        var pendingUpdates = 0;
        foreach (var (factId, parentId, stage) in parents)
        {
            if (!factsBySource.TryGetValue((parentId, stage), out var parentFactId)) { missingParents++; continue; }
            if (factId == parentFactId) throw new InvalidDataException("A budget fact cannot be its own parent.");
            var fact = new BudgetFact { Id = factId, FactKind = "", Title = "", AmountState = "", CurrencyCode = "" };
            db.BudgetFacts.Attach(fact);
            fact.ParentBudgetFactId = parentFactId;
            db.Entry(fact).Property(x => x.ParentBudgetFactId).IsModified = true;
            if (++pendingUpdates >= 500)
            {
                await db.SaveChangesAsync(cancellationToken);
                db.ChangeTracker.Clear();
                pendingUpdates = 0;
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        db.ChangeTracker.Clear();
        if (missingParents > 0) logger.LogWarning("Department {DepartmentId} has {Count} versioned rows whose parent was not in the source snapshot", departmentId, missingParents);
    }

    private async Task<RawResponse> StoreResponseAsync<T>(long batchId, BicamResponse<T> response, long? priorResponseId, CancellationToken cancellationToken)
    {
        var raw = new RawResponse
        {
            ImportBatchId = batchId,
            RequestUri = response.RequestUri.AbsoluteUri,
            RequestKey = SHA256.HashData(Encoding.UTF8.GetBytes(response.RequestUri.AbsoluteUri)),
            FetchedAtUtc = DateTime.UtcNow,
            HttpStatus = checked((short)response.StatusCode),
            ContentType = response.ContentType,
            ETag = response.ETag,
            LastModifiedUtc = response.LastModified?.UtcDateTime,
            ContentSha256 = response.ContentSha256,
            Body = response.RawBody,
            PriorRawResponseId = priorResponseId
        };
        db.RawResponses.Add(raw);
        await db.SaveChangesAsync(cancellationToken);
        return raw;
    }
}
