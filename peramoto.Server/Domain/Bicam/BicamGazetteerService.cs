namespace peramoto.Server.Domain.Bicam;

public interface IBicamGazetteerService
{
    BicamResult<BicamPlaceNamesDto> GetPlaceNames(string? q, int limit);
    Task<BicamResult<BicamGazetteerSuggestionsDto>> GetSuggestionsAsync(long? afterId, long? batchId, int limit, string? q, CancellationToken cancellationToken);
}

public sealed class BicamGazetteerService(IBicamUnitOfWork unitOfWork, IBicamSnapshotService snapshots, ILocalGazetteer gazetteer) : IBicamGazetteerService
{
    public BicamResult<BicamPlaceNamesDto> GetPlaceNames(string? q, int limit)
    {
        var query = q?.Trim();
        if (query is null || query.Length is < 2 or > 100 || limit is < 1 or > 20)
            return BicamResult<BicamPlaceNamesDto>.Invalid("Invalid place-name query");
        return BicamResult<BicamPlaceNamesDto>.Success(new(gazetteer.SuggestNames(query, limit)));
    }

    public async Task<BicamResult<BicamGazetteerSuggestionsDto>> GetSuggestionsAsync(long? afterId, long? batchId, int limit, string? q, CancellationToken cancellationToken)
    {
        if (!BicamRules.ValidPagination(afterId, batchId, limit, q))
            return BicamResult<BicamGazetteerSuggestionsDto>.Invalid("Invalid pagination or search parameter");
        var snapshot = await snapshots.GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamGazetteerSuggestionsDto>.CheckSnapshot(snapshot, batchId);
        if (unavailable is not null) return unavailable;
        var matches = new List<BicamGazetteerSuggestionDto>();
        var cursor = afterId ?? 0;
        while (matches.Count <= limit)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rows = await unitOfWork.Projects.GetPageAsync(snapshot.BatchId!.Value, cursor, 500, q, cancellationToken);
            if (rows.Count == 0) break;
            foreach (var row in rows)
            {
                cursor = row.Id;
                var places = gazetteer.Find(row.Title);
                if (places.Count == 0) continue;
                matches.Add(new(BicamRules.Id(row.Id), row.Title, BicamRules.Amount(row.Amount), row.AmountState,
                    row.RequestUri, row.RecordLocator, places));
                if (matches.Count > limit) break;
            }
            if (rows.Count < 500) break;
        }
        var items = matches.Take(limit).ToArray();
        return BicamResult<BicamGazetteerSuggestionsDto>.Success(new(snapshot, items, matches.Count > limit ? items[^1].Id : null));
    }
}
