using Microsoft.EntityFrameworkCore;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Data.Repositories;

public sealed class BicamProjectRepository(PeramotoDbContext db) : IBicamProjectRepository
{
    public async Task<IReadOnlyList<BicamProjectRow>> GetPageAsync(long batchId, long? afterId, int take, string? q, CancellationToken cancellationToken)
    {
        var query = Rows(batchId);
        if (afterId is not null) query = query.Where(x => x.Id > afterId.Value);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Title.Contains(q));
        return await query.OrderBy(x => x.Id).Take(take)
            .Select(x => new BicamProjectRow(x.Id, x.Title, x.Amount, x.AmountState, x.ExternalId, x.RequestUri, x.RecordLocator, null))
            .ToListAsync(cancellationToken);
    }

    public Task<BicamProjectRow?> GetAsync(long batchId, long id, CancellationToken cancellationToken) =>
        Rows(batchId, false).Where(x => x.Id == id)
            .Select(x => new BicamProjectRow(x.Id, x.Title, x.Amount, x.AmountState, x.ExternalId, x.RequestUri, x.RecordLocator, x.Body))
            .SingleOrDefaultAsync(cancellationToken);

    private IQueryable<ProjectRow> Rows(long batchId, bool filterFiscalYear = true) =>
        from fact in db.BudgetFacts.AsNoTracking()
        join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
        join observation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals observation.Id
        join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
        where fact.ImportBatchId == batchId && (!filterFiscalYear || version.FiscalYear == BicamRules.FiscalYear) &&
              version.Stage == BicamRules.Stage && fact.FactKind == BicamRules.ProjectFactKind
        select new ProjectRow
        {
            Id = fact.Id, Title = fact.Title, Amount = fact.Amount, AmountState = fact.AmountState,
            ExternalId = observation.ExternalId, RequestUri = raw.RequestUri, RecordLocator = observation.RecordLocator, Body = raw.Body
        };

    private sealed class ProjectRow
    {
        public long Id { get; init; }
        public required string Title { get; init; }
        public decimal? Amount { get; init; }
        public required string AmountState { get; init; }
        public string? ExternalId { get; init; }
        public required string RequestUri { get; init; }
        public required string RecordLocator { get; init; }
        public byte[]? Body { get; init; }
    }
}
