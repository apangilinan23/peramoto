using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using peramoto.Server.BetterGov;
using peramoto.Server.Data;

namespace peramoto.Server.Controllers;

[ApiController]
[Route("api/v1/bicam/2027")]
public sealed class BicamController(PeramotoDbContext db, BicamSyncQueue syncQueue) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        var raw = await db.RawResponses.AsNoTracking()
            .Where(x => x.ImportBatchId == snapshot.BatchId && x.RequestUri == BicamImportService.OverviewUrl && x.HttpStatus == 200)
            .OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (raw?.Body is null) throw new InvalidDataException("Published Bicam snapshot is missing its overview response.");
        using var document = JsonDocument.Parse(raw.Body);
        return Ok(new BicamOverviewDto(snapshot, "BetterGov.PH (independent provider)", document.RootElement.Clone()));
    }

    [HttpGet("projects")]
    public async Task<IActionResult> GetProjects([FromQuery] long? afterId, [FromQuery] long? batchId, [FromQuery] int limit = 25,
        [FromQuery] string? q = null, CancellationToken cancellationToken = default)
    {
        if (afterId < 1 || batchId < 1 || (afterId is not null && batchId is null) || limit is < 1 or > 100 || q?.Length > 200)
            return BadRequest(new ProblemDetails { Title = "Invalid pagination or search parameter", Status = 400 });
        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        if (batchId is not null && batchId != snapshot.BatchId)
            return Conflict(new ProblemDetails { Title = "The published snapshot changed; restart pagination.", Status = 409 });

        var query = from fact in db.BudgetFacts.AsNoTracking()
                    join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
                    join observation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals observation.Id
                    join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                    where fact.ImportBatchId == snapshot.BatchId && version.FiscalYear == 2027 && version.Stage == "Bicam" && fact.FactKind == "Project"
                    select new { fact.Id, fact.Title, fact.Amount, fact.AmountState, observation.ExternalId, observation.RecordLocator, raw.RequestUri };
        if (afterId is not null) query = query.Where(x => x.Id > afterId.Value);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Title.Contains(q));
        var rows = await query.OrderBy(x => x.Id).Take(limit + 1).ToListAsync(cancellationToken);
        var hasMore = rows.Count > limit;
        var items = rows.Take(limit).Select(x => new BicamProjectDto(
            x.Id.ToString(CultureInfo.InvariantCulture), x.Title, x.Amount?.ToString("0.00", CultureInfo.InvariantCulture),
            x.AmountState, x.ExternalId, x.RequestUri, x.RecordLocator)).ToArray();
        return Ok(new BicamProjectsDto(snapshot, items, hasMore ? items[^1].Id : null));
    }

    [HttpGet("projects/{id:long}")]
    public async Task<IActionResult> GetProject(long id, CancellationToken cancellationToken)
    {
        if (id < 1) return BadRequest();
        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        var row = await (from fact in db.BudgetFacts.AsNoTracking()
                         join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
                         join observation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals observation.Id
                         join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                         where fact.Id == id && fact.ImportBatchId == snapshot.BatchId && version.Stage == "Bicam" && fact.FactKind == "Project"
                         select new { fact.Id, fact.Title, fact.Amount, fact.AmountState, observation.ExternalId, observation.RecordLocator, raw.RequestUri, raw.Body }).SingleOrDefaultAsync(cancellationToken);
        if (row is null) return NotFound();
        if (row.Body is null || !row.RecordLocator.StartsWith("/data/rows/", StringComparison.Ordinal) ||
            !int.TryParse(row.RecordLocator.AsSpan("/data/rows/".Length), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            throw new InvalidDataException("Published Bicam project has invalid source evidence.");
        using var document = JsonDocument.Parse(row.Body);
        var rows = document.RootElement.GetProperty("data").GetProperty("rows");
        if (index < 0 || index >= rows.GetArrayLength()) throw new InvalidDataException("Published Bicam project source locator is out of range.");
        var project = new BicamProjectDto(row.Id.ToString(CultureInfo.InvariantCulture), row.Title,
            row.Amount?.ToString("0.00", CultureInfo.InvariantCulture), row.AmountState, row.ExternalId, row.RequestUri, row.RecordLocator);
        return Ok(new BicamProjectDetailDto(snapshot, project, rows[index].Clone()));
    }

    [HttpGet("map/projects")]
    public async Task<IActionResult> GetMapProjects([FromQuery] BicamMapQuery parameters, CancellationToken cancellationToken)
    {
        if (parameters.South is null || parameters.North is null || parameters.West is null || parameters.East is null ||
            parameters.South < -90 || parameters.North > 90 || parameters.South > parameters.North ||
            parameters.West < -180 || parameters.East > 180 || parameters.West > parameters.East ||
            parameters.Limit is < 1 or > 500 || parameters.Q?.Length > 200 || parameters.AreaId < 1 || parameters.AgencyId < 1 ||
            parameters.BatchId < 1 || parameters.AfterFactId < 1 || parameters.AfterLocationId < 1 ||
            (parameters.AfterFactId is null) != (parameters.AfterLocationId is null) ||
            (parameters.AfterFactId is not null && parameters.BatchId is null))
            return BadRequest(new ProblemDetails { Title = "Invalid map bounds, filters or pagination parameters", Status = 400 });

        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        if (parameters.BatchId is not null && parameters.BatchId != snapshot.BatchId)
            return Conflict(new ProblemDetails { Title = "The published snapshot changed; restart pagination.", Status = 409 });

        var query = MapRows(snapshot.BatchId.Value).Where(x => x.Latitude >= parameters.South && x.Latitude <= parameters.North &&
            x.Longitude >= parameters.West && x.Longitude <= parameters.East);
        if (!string.IsNullOrWhiteSpace(parameters.Q)) query = query.Where(x => x.Title.Contains(parameters.Q));
        if (parameters.AreaId is not null)
            query = query.Where(x => x.AreaId == parameters.AreaId || db.GeographicAreas.Any(area => area.Id == x.AreaId &&
                (area.ParentAreaId == parameters.AreaId || db.GeographicAreas.Any(parent => parent.Id == area.ParentAreaId && parent.ParentAreaId == parameters.AreaId))));
        if (parameters.AgencyId is not null)
            query = query.Where(x => db.FactAgencies.Any(a => a.BudgetFactId == x.FactId && a.AgencyId == parameters.AgencyId));

        var pointCount = await query.LongCountAsync(cancellationToken);
        var factCount = await query.Select(x => x.FactId).Distinct().LongCountAsync(cancellationToken);
        if (parameters.AfterFactId is not null)
            query = query.Where(x => x.FactId > parameters.AfterFactId ||
                (x.FactId == parameters.AfterFactId && x.LocationId > parameters.AfterLocationId));
        var rows = await query.OrderBy(x => x.FactId).ThenBy(x => x.LocationId).Take(parameters.Limit + 1).ToListAsync(cancellationToken);
        var page = rows.Take(parameters.Limit).ToArray();
        var factIds = page.Select(x => x.FactId).Distinct().ToArray();
        var agencies = await (from link in db.FactAgencies.AsNoTracking()
                              join agency in db.Agencies.AsNoTracking() on link.AgencyId equals agency.Id
                              join observation in db.SourceObservations.AsNoTracking() on link.SourceObservationId equals observation.Id
                              join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                              where factIds.Contains(link.BudgetFactId)
                              select new { link.BudgetFactId, agency.Id, agency.Name, link.Role, raw.RequestUri, observation.RecordLocator }).Distinct().ToListAsync(cancellationToken);
        var items = page.Select(x => new BicamMapPointDto(
            x.FactId.ToString(CultureInfo.InvariantCulture), x.LocationId.ToString(CultureInfo.InvariantCulture),
            x.Title, x.Latitude, x.Longitude, x.Amount?.ToString("0.00", CultureInfo.InvariantCulture), x.AmountState,
            x.AreaId?.ToString(CultureInfo.InvariantCulture), x.FactSourceUri, x.FactRecordLocator,
            x.LocationSourceName, x.LocationSourceType, x.LocationSourceUri, x.LocationRecordLocator,
            agencies.Where(a => a.BudgetFactId == x.FactId).Select(a => new BicamMapAgencyDto(a.Id.ToString(CultureInfo.InvariantCulture), a.Name, a.Role, a.RequestUri, a.RecordLocator)).ToArray())).ToArray();
        var last = rows.Count > parameters.Limit ? page[^1] : null;
        return Ok(new BicamMapPageDto(snapshot, items, pointCount.ToString(CultureInfo.InvariantCulture),
            factCount.ToString(CultureInfo.InvariantCulture), last?.FactId.ToString(CultureInfo.InvariantCulture),
            last?.LocationId.ToString(CultureInfo.InvariantCulture),
            "Counts include only verified exact locations linked to confirmed project identities. Geographic allocation totals are unavailable; an allocation may cover multiple locations."));
    }

    [HttpGet("map/filters")]
    public async Task<IActionResult> GetMapFilters(CancellationToken cancellationToken)
    {
        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        var rows = MapRows(snapshot.BatchId.Value);
        var assignedAreas = rows.Where(r => r.AreaId != null).Select(r => r.AreaId!.Value).Distinct();
        var areas = await db.GeographicAreas.AsNoTracking().Where(a => assignedAreas.Contains(a.Id) ||
                db.GeographicAreas.Any(child => assignedAreas.Contains(child.Id) && child.ParentAreaId == a.Id) ||
                db.GeographicAreas.Any(child => assignedAreas.Contains(child.Id) && db.GeographicAreas.Any(parent => parent.Id == child.ParentAreaId && parent.ParentAreaId == a.Id)))
            .OrderBy(a => a.Name).Select(a => new { a.Id, a.Name, a.AreaType, a.ParentAreaId }).ToListAsync(cancellationToken);
        var agencies = await db.Agencies.AsNoTracking().Where(a => db.FactAgencies.Any(f => f.AgencyId == a.Id && rows.Any(r => r.FactId == f.BudgetFactId)))
            .OrderBy(a => a.Name).Select(a => new { a.Id, a.Name }).ToListAsync(cancellationToken);
        return Ok(new BicamMapFiltersDto(snapshot,
            areas.Select(a => new BicamMapAreaDto(a.Id.ToString(CultureInfo.InvariantCulture), a.Name, a.AreaType, a.ParentAreaId?.ToString(CultureInfo.InvariantCulture))).ToArray(),
            agencies.Select(a => new BicamMapFilterAgencyDto(a.Id.ToString(CultureInfo.InvariantCulture), a.Name)).ToArray()));
    }

    private IQueryable<BicamMapRow> MapRows(long batchId) =>
        from location in db.ProjectLocations.AsNoTracking()
        join project in db.Projects.AsNoTracking() on location.ProjectId equals project.Id
        join link in db.FactProjectLinks.AsNoTracking().Where(x => x.DecisionStatus == "Confirmed" && x.RelationshipType == "SameProject")
            .Select(x => new { x.BudgetFactId, x.ProjectId }).Distinct() on location.ProjectId equals link.ProjectId
        join fact in db.BudgetFacts.AsNoTracking() on link.BudgetFactId equals fact.Id
        join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
        join factObservation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals factObservation.Id
        join factRaw in db.RawResponses.AsNoTracking() on factObservation.RawResponseId equals factRaw.Id
        join locationObservation in db.SourceObservations.AsNoTracking() on location.SourceObservationId equals locationObservation.Id
        join locationRaw in db.RawResponses.AsNoTracking() on locationObservation.RawResponseId equals locationRaw.Id
        join locationBatch in db.ImportBatches.AsNoTracking() on locationRaw.ImportBatchId equals locationBatch.Id
        join locationDataset in db.SourceDatasets.AsNoTracking() on locationBatch.SourceDatasetId equals locationDataset.Id
        join locationSource in db.DataSources.AsNoTracking() on locationDataset.DataSourceId equals locationSource.Id
        where fact.ImportBatchId == batchId && fact.FactKind == "Project" && version.FiscalYear == 2027 && version.Stage == "Bicam" &&
              project.IdentityStatus == "Confirmed" && location.LocationType == "Exact" && location.VerificationStatus == "Verified" && location.Latitude != null && location.Longitude != null &&
              db.FactProjectLinks.Where(x => x.BudgetFactId == fact.Id && x.DecisionStatus == "Confirmed" && x.RelationshipType == "SameProject").Select(x => x.ProjectId).Distinct().Count() == 1
        select new BicamMapRow
        {
            FactId = fact.Id, LocationId = location.Id, Title = fact.Title, Latitude = location.Latitude.Value,
            Longitude = location.Longitude.Value, Amount = fact.Amount, AmountState = fact.AmountState,
            AreaId = location.GeographicAreaId, FactSourceUri = factRaw.RequestUri, FactRecordLocator = factObservation.RecordLocator,
            LocationSourceName = locationSource.Name, LocationSourceType = locationSource.SourceType,
            LocationSourceUri = locationRaw.RequestUri, LocationRecordLocator = locationObservation.RecordLocator
        };

    [HttpGet("map/place-names")]
    public IActionResult GetPlaceNames([FromServices] LocalGazetteer gazetteer, [FromQuery] string? q, [FromQuery] int limit = 10)
    {
        var query = q?.Trim();
        if (query is null || query.Length is < 2 or > 100 || limit is < 1 or > 20)
            return BadRequest(new ProblemDetails { Title = "Invalid place-name query", Status = 400 });
        return Ok(new BicamPlaceNamesDto(gazetteer.SuggestNames(query, limit)));
    }

    [HttpGet("map/gazetteer")]
    public async Task<IActionResult> GetGazetteerSuggestions([FromServices] LocalGazetteer gazetteer,
        [FromQuery] long? afterId, [FromQuery] long? batchId, [FromQuery] int limit = 30,
        [FromQuery] string? q = null, CancellationToken cancellationToken = default)
    {
        if (afterId < 1 || batchId < 1 || (afterId is not null && batchId is null) || limit is < 1 or > 100 || q?.Length > 200)
            return BadRequest(new ProblemDetails { Title = "Invalid pagination or search parameter", Status = 400 });
        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        if (batchId is not null && batchId != snapshot.BatchId)
            return Conflict(new ProblemDetails { Title = "The published snapshot changed; restart pagination.", Status = 409 });

        var query = from fact in db.BudgetFacts.AsNoTracking()
                    join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
                    join observation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals observation.Id
                    join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                    where fact.ImportBatchId == snapshot.BatchId && version.FiscalYear == 2027 &&
                          version.Stage == "Bicam" && fact.FactKind == "Project"
                    select new { fact.Id, fact.Title, fact.Amount, fact.AmountState, raw.RequestUri, observation.RecordLocator };
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Title.Contains(q));
        var matches = new List<BicamGazetteerSuggestionDto>();
        var cursor = afterId ?? 0;
        while (matches.Count <= limit)
        {
            var rows = await query.Where(x => x.Id > cursor).OrderBy(x => x.Id).Take(500).ToListAsync(cancellationToken);
            if (rows.Count == 0) break;
            foreach (var row in rows)
            {
                cursor = row.Id;
                var places = gazetteer.Find(row.Title);
                if (places.Count == 0) continue;
                matches.Add(new BicamGazetteerSuggestionDto(row.Id.ToString(CultureInfo.InvariantCulture), row.Title,
                    row.Amount?.ToString("0.00", CultureInfo.InvariantCulture), row.AmountState,
                    row.RequestUri, row.RecordLocator, places));
                if (matches.Count > limit) break;
            }
            if (rows.Count < 500) break;
        }
        var items = matches.Take(limit).ToArray();
        return Ok(new BicamGazetteerSuggestionsDto(snapshot, items,
            matches.Count > limit ? items[^1].Id : null));
    }

    [HttpGet("map/candidates")]
    public async Task<IActionResult> GetMapCandidates([FromQuery] BicamMapCandidateQuery parameters, CancellationToken cancellationToken)
    {
        if (parameters.South is null || parameters.North is null || parameters.West is null || parameters.East is null ||
            parameters.South < -90 || parameters.North > 90 || parameters.South > parameters.North ||
            parameters.West < -180 || parameters.East > 180 || parameters.West > parameters.East ||
            parameters.Limit is < 1 or > 500 || parameters.Q?.Length > 200 || parameters.BatchId < 1 || parameters.AfterFactId < 1 ||
            (parameters.AfterFactId is not null && parameters.BatchId is null))
            return BadRequest(new ProblemDetails { Title = "Invalid map bounds or pagination parameters", Status = 400 });
        syncQueue.Request();
        var snapshot = await GetSnapshotAsync(cancellationToken);
        if (snapshot.BatchId is null) return PendingOrUnavailable(snapshot);
        if (parameters.BatchId is not null && parameters.BatchId != snapshot.BatchId)
            return Conflict(new ProblemDetails { Title = "The published snapshot changed; restart pagination.", Status = 409 });

        var facts = from fact in db.BudgetFacts.AsNoTracking()
                    join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
                    where fact.ImportBatchId == snapshot.BatchId && fact.FactKind == "Project" && version.FiscalYear == 2027 && version.Stage == "Bicam"
                    select fact;
        var total = await facts.LongCountAsync(cancellationToken);
        var processed = await (from fact in facts join result in db.GeocodeResults.AsNoTracking() on fact.Id equals result.BudgetFactId select result.Id).LongCountAsync(cancellationToken);
        var query = from fact in facts
                    join result in db.GeocodeResults.AsNoTracking() on fact.Id equals result.BudgetFactId
                    join observation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals observation.Id
                    join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                    where result.Status == "Matched" && result.Latitude >= parameters.South && result.Latitude <= parameters.North &&
                          result.Longitude >= parameters.West && result.Longitude <= parameters.East
                    select new { fact.Id, fact.Title, fact.Amount, fact.AmountState, result.Latitude, result.Longitude,
                        result.DisplayName, result.OsmType, result.OsmId, result.Category, result.PlaceType, result.FetchedAtUtc,
                        raw.RequestUri, observation.RecordLocator };
        if (!string.IsNullOrWhiteSpace(parameters.Q)) query = query.Where(x => x.Title.Contains(parameters.Q));
        var count = await query.LongCountAsync(cancellationToken);
        if (parameters.AfterFactId is not null) query = query.Where(x => x.Id > parameters.AfterFactId);
        var rows = await query.OrderBy(x => x.Id).Take(parameters.Limit + 1).ToListAsync(cancellationToken);
        var items = rows.Take(parameters.Limit).Select(x => new BicamMapCandidateDto(
            x.Id.ToString(CultureInfo.InvariantCulture), x.Title, x.Latitude!.Value, x.Longitude!.Value,
            x.Amount?.ToString("0.00", CultureInfo.InvariantCulture), x.AmountState, x.DisplayName,
            x.OsmType, x.OsmId?.ToString(CultureInfo.InvariantCulture), x.Category, x.PlaceType, AsUtc(x.FetchedAtUtc), x.RequestUri, x.RecordLocator)).ToArray();
        return Ok(new BicamMapCandidatesDto(snapshot, items, count.ToString(CultureInfo.InvariantCulture),
            processed.ToString(CultureInfo.InvariantCulture), total.ToString(CultureInfo.InvariantCulture),
            rows.Count > parameters.Limit ? items[^1].Id : null,
            "Unverified geocoder suggestions, not verified project locations. A result may represent a road or an area rather than the project site."));
    }

    private async Task<BicamSnapshotDto> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        var dataset = await (from item in db.SourceDatasets.AsNoTracking()
                             join source in db.DataSources.AsNoTracking() on item.DataSourceId equals source.Id
                             where source.Name == BicamImportService.ProviderName && source.SourceType == "Independent" && item.DatasetKey == BicamImportService.DatasetKey && item.FiscalYear == 2027
                             select item.Id).SingleOrDefaultAsync(cancellationToken);
        if (dataset == 0) return new BicamSnapshotDto(null, null, null, "Importing");
        var publication = await db.DatasetPublications.AsNoTracking().SingleOrDefaultAsync(x => x.SourceDatasetId == dataset, cancellationToken);
        var last = await db.DataSyncHistory.AsNoTracking().Where(x => x.SourceDatasetId == dataset)
            .OrderByDescending(x => x.StartedAtUtc).FirstOrDefaultAsync(cancellationToken);
        var state = last?.Outcome switch
        {
            "Failed" => publication?.ActiveImportBatchId is null ? "Unavailable" : "Stale",
            "InProgress" => publication?.ActiveImportBatchId is null ? "Importing" : "Refreshing",
            _ => publication?.ActiveImportBatchId is null ? "Importing" : "Available"
        };
        return new BicamSnapshotDto(publication?.ActiveImportBatchId, AsUtc(publication?.PublishedAtUtc), AsUtc(last?.FinishedAtUtc), state);
    }

    private static DateTimeOffset? AsUtc(DateTime? value) =>
        value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));

    private IActionResult PendingOrUnavailable(BicamSnapshotDto snapshot) =>
        snapshot.State == "Unavailable"
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, snapshot)
            : Accepted(snapshot);
}

public sealed record BicamSnapshotDto(long? BatchId, DateTimeOffset? PublishedAtUtc, DateTimeOffset? LastCheckedAtUtc, string State);
public sealed record BicamOverviewDto(BicamSnapshotDto Snapshot, string Attribution, JsonElement SourceResponse);
public sealed record BicamProjectDto(string Id, string Title, string? AmountPhp, string AmountState, string? SourceRecordId, string SourceRequestUri, string SourceRecordLocator);
public sealed record BicamProjectsDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamProjectDto> Items, string? NextAfterId);
public sealed record BicamProjectDetailDto(BicamSnapshotDto Snapshot, BicamProjectDto Project, JsonElement SourceRecord);

public sealed class BicamMapQuery
{
    public decimal? South { get; set; }
    public decimal? North { get; set; }
    public decimal? West { get; set; }
    public decimal? East { get; set; }
    public string? Q { get; set; }
    public long? AreaId { get; set; }
    public long? AgencyId { get; set; }
    public long? BatchId { get; set; }
    public long? AfterFactId { get; set; }
    public long? AfterLocationId { get; set; }
    public int Limit { get; set; } = 100;
}

public sealed record BicamMapPointDto(string Id, string LocationId, string Title, decimal Latitude, decimal Longitude,
    string? AmountPhp, string AmountState, string? AreaId, string SourceRequestUri, string SourceRecordLocator,
    string LocationSourceName, string LocationSourceType, string LocationSourceUri, string LocationRecordLocator,
    IReadOnlyList<BicamMapAgencyDto> Agencies)
{
    public string LocationType => "Exact";
    public string VerificationStatus => "Verified";
}
public sealed record BicamMapAgencyDto(string Id, string Name, string Role, string SourceRequestUri, string SourceRecordLocator);
public sealed record BicamMapPageDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamMapPointDto> Items,
    string PointCount, string SourceRowCount, string? NextAfterFactId, string? NextAfterLocationId, string CoverageNote)
{
    public int FiscalYear => 2027;
    public string BudgetVersion => "Bicam";
}
public sealed record BicamMapAreaDto(string Id, string Name, string AreaType, string? ParentAreaId);
public sealed record BicamMapFilterAgencyDto(string Id, string Name);
public sealed record BicamMapFiltersDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamMapAreaDto> Areas, IReadOnlyList<BicamMapFilterAgencyDto> Agencies);
public sealed record BicamPlaceNamesDto(IReadOnlyList<string> Items);
public sealed record BicamGazetteerSuggestionDto(string Id, string Title, string? AmountPhp, string AmountState,
    string SourceRequestUri, string SourceRecordLocator, IReadOnlyList<GazetteerPlace> Places);
public sealed record BicamGazetteerSuggestionsDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamGazetteerSuggestionDto> Items, string? NextAfterId)
{
    public string Attribution => "Philippine Statistics Authority, Philippine Standard Geographic Code (2Q 2026); reference points derived from PSA/NAMRIA boundaries (4Q 2023) via Tenasia/ph-psgc and faeldon/philippines-json-maps.";
    public string CoverageNote => "Place names are unverified text matches and may be ambiguous or unrelated to the project. Reference points identify administrative areas, not project sites; provinces have no point.";
}
public sealed class BicamMapCandidateQuery
{
    public decimal? South { get; set; }
    public decimal? North { get; set; }
    public decimal? West { get; set; }
    public decimal? East { get; set; }
    public string? Q { get; set; }
    public long? BatchId { get; set; }
    public long? AfterFactId { get; set; }
    public int Limit { get; set; } = 100;
}
public sealed record BicamMapCandidateDto(string Id, string Title, decimal Latitude, decimal Longitude, string? AmountPhp,
    string AmountState, string? MatchedPlace, string? OsmType, string? OsmId, string? Category, string? PlaceType,
    DateTimeOffset? GeocodedAtUtc, string SourceRequestUri, string SourceRecordLocator)
{
    public string VerificationStatus => "Unverified";
    public string LocationType => "GeocodedCandidate";
}
public sealed record BicamMapCandidatesDto(BicamSnapshotDto Snapshot, IReadOnlyList<BicamMapCandidateDto> Items,
    string CandidateCount, string ProcessedSourceRows, string TotalSourceRows, string? NextAfterFactId, string CoverageNote)
{
    public string GeocoderAttribution => "© OpenStreetMap contributors";
}
internal sealed class BicamMapRow
{
    public long FactId { get; init; }
    public long LocationId { get; init; }
    public required string Title { get; init; }
    public decimal Latitude { get; init; }
    public decimal Longitude { get; init; }
    public decimal? Amount { get; init; }
    public required string AmountState { get; init; }
    public long? AreaId { get; init; }
    public required string FactSourceUri { get; init; }
    public required string FactRecordLocator { get; init; }
    public required string LocationSourceName { get; init; }
    public required string LocationSourceType { get; init; }
    public required string LocationSourceUri { get; init; }
    public required string LocationRecordLocator { get; init; }
}
