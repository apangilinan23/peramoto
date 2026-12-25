using System.Threading.Channels;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.BetterGov;

public sealed class BicamSyncQueue : IBicamSyncRequest
{
    private readonly Channel<bool> requests = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    {
        FullMode = BoundedChannelFullMode.DropWrite,
        SingleReader = true
    });

    public void Request() => requests.Writer.TryWrite(true);
    internal IAsyncEnumerable<bool> ReadAllAsync(CancellationToken cancellationToken) => requests.Reader.ReadAllAsync(cancellationToken);
}

public sealed class BicamSyncWorker(
    BicamSyncQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<BicamSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var _ in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<BicamImportService>().SynchronizeIfDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Bicam synchronization failed");
            }
        }
    }
}
