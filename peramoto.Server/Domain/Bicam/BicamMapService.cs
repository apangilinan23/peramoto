namespace peramoto.Server.Domain.Bicam;

public interface IBicamMapService
{
    Task<BicamResult<BicamMapPageDto>> GetProjectsAsync(BicamMapQuery query, CancellationToken cancellationToken);
    Task<BicamResult<BicamMapFiltersDto>> GetFiltersAsync(CancellationToken cancellationToken);
    Task<BicamResult<BicamMapCandidatesDto>> GetCandidatesAsync(BicamMapCandidateQuery query, CancellationToken cancellationToken);
}

public sealed class BicamMapService(IBicamUnitOfWork unitOfWork, IBicamSnapshotService snapshots) : IBicamMapService
{
    public async Task<BicamResult<BicamMapPageDto>> GetProjectsAsync(BicamMapQuery query, CancellationToken cancellationToken)
    {
        if (!query.IsValid) return BicamResult<BicamMapPageDto>.Invalid("Invalid map bounds, filters or pagination parameters");
        var snapshot = await snapshots.GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamMapPageDto>.CheckSnapshot(snapshot, query.BatchId);
        if (unavailable is not null) return unavailable;
        var data = await unitOfWork.Map.GetProjectsAsync(snapshot.BatchId!.Value, query, cancellationToken);
        var page = data.Rows.Take(query.Limit).ToArray();
        var agencies = data.Agencies.ToLookup(a => a.FactId);
        var items = page.Select(x => new BicamMapPointDto(
            BicamRules.Id(x.FactId), BicamRules.Id(x.LocationId), x.Title, x.Latitude!.Value, x.Longitude!.Value,
            BicamRules.Amount(x.Amount), x.AmountState, x.AreaId is null ? null : BicamRules.Id(x.AreaId.Value),
            x.FactSourceUri, x.FactRecordLocator, x.LocationSourceName, x.LocationSourceType, x.LocationSourceUri, x.LocationRecordLocator,
            agencies[x.FactId].Select(a => new BicamMapAgencyDto(BicamRules.Id(a.Id), a.Name, a.Role, a.RequestUri, a.RecordLocator)).ToArray())).ToArray();
        var last = data.Rows.Count > query.Limit ? page[^1] : null;
        return BicamResult<BicamMapPageDto>.Success(new(snapshot, items, BicamRules.Id(data.PointCount), BicamRules.Id(data.FactCount),
            last is null ? null : BicamRules.Id(last.FactId), last is null ? null : BicamRules.Id(last.LocationId),
            "Counts include only verified exact locations linked to confirmed project identities. Geographic allocation totals are unavailable; an allocation may cover multiple locations."));
    }

    public async Task<BicamResult<BicamMapFiltersDto>> GetFiltersAsync(CancellationToken cancellationToken)
    {
        var snapshot = await snapshots.GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamMapFiltersDto>.CheckSnapshot(snapshot);
        if (unavailable is not null) return unavailable;
        var data = await unitOfWork.Map.GetFiltersAsync(snapshot.BatchId!.Value, cancellationToken);
        return BicamResult<BicamMapFiltersDto>.Success(new(snapshot,
            data.Areas.Select(a => new BicamMapAreaDto(BicamRules.Id(a.Id), a.Name, a.AreaType,
                a.ParentAreaId is null ? null : BicamRules.Id(a.ParentAreaId.Value))).ToArray(),
            data.Agencies.Select(a => new BicamMapFilterAgencyDto(BicamRules.Id(a.Id), a.Name)).ToArray()));
    }

    public async Task<BicamResult<BicamMapCandidatesDto>> GetCandidatesAsync(BicamMapCandidateQuery query, CancellationToken cancellationToken)
    {
        if (!query.IsValid) return BicamResult<BicamMapCandidatesDto>.Invalid("Invalid map bounds or pagination parameters");
        var snapshot = await snapshots.GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamMapCandidatesDto>.CheckSnapshot(snapshot, query.BatchId);
        if (unavailable is not null) return unavailable;
        var data = await unitOfWork.Map.GetCandidatesAsync(snapshot.BatchId!.Value, query, cancellationToken);
        var items = data.Rows.Take(query.Limit).Select(x => new BicamMapCandidateDto(
            BicamRules.Id(x.Id), x.Title, x.Latitude, x.Longitude, BicamRules.Amount(x.Amount), x.AmountState, x.DisplayName,
            x.OsmType, x.OsmId is null ? null : BicamRules.Id(x.OsmId.Value), x.Category, x.PlaceType, BicamRules.AsUtc(x.FetchedAtUtc),
            x.RequestUri, x.RecordLocator)).ToArray();
        return BicamResult<BicamMapCandidatesDto>.Success(new(snapshot, items, BicamRules.Id(data.Count), BicamRules.Id(data.Processed),
            BicamRules.Id(data.Total), data.Rows.Count > query.Limit ? items[^1].Id : null,
            "Unverified geocoder suggestions, not verified project locations. A result may represent a road or an area rather than the project site."));
    }
}
