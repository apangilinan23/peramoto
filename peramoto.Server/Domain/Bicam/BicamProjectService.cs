using System.Globalization;
using System.Text.Json;

namespace peramoto.Server.Domain.Bicam;

public interface IBicamProjectService
{
    Task<BicamResult<BicamProjectsDto>> GetProjectsAsync(long? afterId, long? batchId, int limit, string? q, CancellationToken cancellationToken);
    Task<BicamResult<BicamProjectDetailDto>> GetProjectAsync(long id, CancellationToken cancellationToken);
}

public sealed class BicamProjectService(IBicamUnitOfWork unitOfWork, IBicamSnapshotService snapshots) : IBicamProjectService
{
    public async Task<BicamResult<BicamProjectsDto>> GetProjectsAsync(long? afterId, long? batchId, int limit, string? q, CancellationToken cancellationToken)
    {
        if (!BicamRules.ValidPagination(afterId, batchId, limit, q))
            return BicamResult<BicamProjectsDto>.Invalid("Invalid pagination or search parameter");
        var snapshot = await snapshots.GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamProjectsDto>.CheckSnapshot(snapshot, batchId);
        if (unavailable is not null) return unavailable;
        var rows = await unitOfWork.Projects.GetPageAsync(snapshot.BatchId!.Value, afterId, limit + 1, q, cancellationToken);
        var items = rows.Take(limit).Select(ToDto).ToArray();
        return BicamResult<BicamProjectsDto>.Success(new(snapshot, items, rows.Count > limit ? items[^1].Id : null));
    }

    public async Task<BicamResult<BicamProjectDetailDto>> GetProjectAsync(long id, CancellationToken cancellationToken)
    {
        if (id < 1) return BicamResult<BicamProjectDetailDto>.Invalid();
        var snapshot = await snapshots.GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamProjectDetailDto>.CheckSnapshot(snapshot);
        if (unavailable is not null) return unavailable;
        var row = await unitOfWork.Projects.GetAsync(snapshot.BatchId!.Value, id, cancellationToken);
        if (row is null) return new(BicamResultKind.NotFound);
        return BicamResult<BicamProjectDetailDto>.Success(new(snapshot, ToDto(row), ReadEvidence(row)));
    }

    internal static BicamProjectDto ToDto(BicamProjectRow row) => new(BicamRules.Id(row.Id), row.Title,
        BicamRules.Amount(row.Amount), row.AmountState, row.ExternalId, row.RequestUri, row.RecordLocator);

    private static JsonElement ReadEvidence(BicamProjectRow row)
    {
        const string prefix = "/data/rows/";
        if (row.Body is null || !row.RecordLocator.StartsWith(prefix, StringComparison.Ordinal) ||
            !int.TryParse(row.RecordLocator.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            throw new InvalidDataException("Published Bicam project has invalid source evidence.");
        using var document = JsonDocument.Parse(row.Body);
        var rows = document.RootElement.GetProperty("data").GetProperty("rows");
        if (index < 0 || index >= rows.GetArrayLength())
            throw new InvalidDataException("Published Bicam project source locator is out of range.");
        return rows[index].Clone();
    }
}
