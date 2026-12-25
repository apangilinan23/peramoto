using System.Text.Json;

namespace peramoto.Server.Domain.Bicam;

public interface IBicamSnapshotService
{
    Task<BicamSnapshotDto> GetAsync(CancellationToken cancellationToken);
    Task<BicamResult<BicamOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken);
}

public sealed class BicamSnapshotService(IBicamUnitOfWork unitOfWork, IBicamSyncRequest syncRequest) : IBicamSnapshotService
{
    public async Task<BicamSnapshotDto> GetAsync(CancellationToken cancellationToken)
    {
        syncRequest.Request();
        var data = await unitOfWork.Snapshots.GetAsync(cancellationToken);
        var state = data.Outcome switch
        {
            "Failed" => data.BatchId is null ? "Unavailable" : "Stale",
            "InProgress" => data.BatchId is null ? "Importing" : "Refreshing",
            _ => data.BatchId is null ? "Importing" : "Available"
        };
        return new(data.BatchId, BicamRules.AsUtc(data.PublishedAtUtc), BicamRules.AsUtc(data.FinishedAtUtc), state);
    }

    public async Task<BicamResult<BicamOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken)
    {
        var snapshot = await GetAsync(cancellationToken);
        var unavailable = BicamResult<BicamOverviewDto>.CheckSnapshot(snapshot);
        if (unavailable is not null) return unavailable;
        var body = await unitOfWork.Snapshots.GetOverviewBodyAsync(snapshot.BatchId!.Value, cancellationToken)
            ?? throw new InvalidDataException("Published Bicam snapshot is missing its overview response.");
        using var document = JsonDocument.Parse(body);
        return BicamResult<BicamOverviewDto>.Success(new(snapshot, "BetterGov.PH (independent provider)", document.RootElement.Clone()));
    }
}
