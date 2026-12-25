using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Data.Repositories;

public sealed class BicamUnitOfWork(PeramotoDbContext db) : IBicamUnitOfWork
{
    public IBicamSnapshotRepository Snapshots { get; } = new BicamSnapshotRepository(db);
    public IBicamProjectRepository Projects { get; } = new BicamProjectRepository(db);
    public IBicamMapRepository Map { get; } = new BicamMapRepository(db);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}
