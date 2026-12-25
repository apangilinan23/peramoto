using Microsoft.EntityFrameworkCore;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Data.Repositories;

public sealed class BicamMapRepository(PeramotoDbContext db) : IBicamMapRepository
{
    public async Task<BicamMapData> GetProjectsAsync(long batchId, BicamMapQuery parameters, CancellationToken cancellationToken)
    {
        var query = MapRows(batchId).Where(x => x.Latitude >= parameters.South && x.Latitude <= parameters.North &&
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
        var factIds = rows.Take(parameters.Limit).Select(x => x.FactId).Distinct().ToArray();
        var agencies = await (from link in db.FactAgencies.AsNoTracking()
                              join agency in db.Agencies.AsNoTracking() on link.AgencyId equals agency.Id
                              join observation in db.SourceObservations.AsNoTracking() on link.SourceObservationId equals observation.Id
                              join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                              where factIds.Contains(link.BudgetFactId)
                              select new { link.BudgetFactId, agency.Id, agency.Name, link.Role, raw.RequestUri, observation.RecordLocator })
            .Distinct().ToListAsync(cancellationToken);
        return new(rows, agencies.Select(a => new BicamAgencyRow(a.BudgetFactId, a.Id, a.Name, a.Role, a.RequestUri, a.RecordLocator)).ToArray(), pointCount, factCount);
    }

    public async Task<BicamMapFilterData> GetFiltersAsync(long batchId, CancellationToken cancellationToken)
    {
        var rows = MapRows(batchId);
        var assignedAreas = rows.Where(r => r.AreaId != null).Select(r => r.AreaId!.Value).Distinct();
        var areas = await db.GeographicAreas.AsNoTracking().Where(a => assignedAreas.Contains(a.Id) ||
                db.GeographicAreas.Any(child => assignedAreas.Contains(child.Id) && child.ParentAreaId == a.Id) ||
                db.GeographicAreas.Any(child => assignedAreas.Contains(child.Id) && db.GeographicAreas.Any(parent => parent.Id == child.ParentAreaId && parent.ParentAreaId == a.Id)))
            .OrderBy(a => a.Name).Select(a => new BicamAreaRow(a.Id, a.Name, a.AreaType, a.ParentAreaId)).ToListAsync(cancellationToken);
        var agencies = await db.Agencies.AsNoTracking().Where(a => db.FactAgencies.Any(f => f.AgencyId == a.Id && rows.Any(r => r.FactId == f.BudgetFactId)))
            .OrderBy(a => a.Name).Select(a => new BicamFilterAgencyRow(a.Id, a.Name)).ToListAsync(cancellationToken);
        return new(areas, agencies);
    }

    public async Task<BicamCandidateData> GetCandidatesAsync(long batchId, BicamMapCandidateQuery parameters, CancellationToken cancellationToken)
    {
        var facts = from fact in db.BudgetFacts.AsNoTracking()
                    join version in db.BudgetVersions.AsNoTracking() on fact.BudgetVersionId equals version.Id
                    where fact.ImportBatchId == batchId && fact.FactKind == BicamRules.ProjectFactKind &&
                          version.FiscalYear == BicamRules.FiscalYear && version.Stage == BicamRules.Stage
                    select fact;
        var total = await facts.LongCountAsync(cancellationToken);
        var processed = await (from fact in facts join result in db.GeocodeResults.AsNoTracking() on fact.Id equals result.BudgetFactId select result.Id).LongCountAsync(cancellationToken);
        var query = from fact in facts
                    join result in db.GeocodeResults.AsNoTracking() on fact.Id equals result.BudgetFactId
                    join observation in db.SourceObservations.AsNoTracking() on fact.SourceObservationId equals observation.Id
                    join raw in db.RawResponses.AsNoTracking() on observation.RawResponseId equals raw.Id
                    where result.Status == BicamRules.Matched && result.Latitude >= parameters.South && result.Latitude <= parameters.North &&
                          result.Longitude >= parameters.West && result.Longitude <= parameters.East
                    select new { fact.Id, fact.Title, fact.Amount, fact.AmountState, result.Latitude, result.Longitude,
                        result.DisplayName, result.OsmType, result.OsmId, result.Category, result.PlaceType, result.FetchedAtUtc,
                        raw.RequestUri, observation.RecordLocator };
        if (!string.IsNullOrWhiteSpace(parameters.Q)) query = query.Where(x => x.Title.Contains(parameters.Q));
        var count = await query.LongCountAsync(cancellationToken);
        if (parameters.AfterFactId is not null) query = query.Where(x => x.Id > parameters.AfterFactId);
        var rows = await query.OrderBy(x => x.Id).Take(parameters.Limit + 1)
            .Select(x => new BicamCandidateRow(x.Id, x.Title, x.Latitude!.Value, x.Longitude!.Value, x.Amount, x.AmountState,
                x.DisplayName, x.OsmType, x.OsmId, x.Category, x.PlaceType, x.FetchedAtUtc, x.RequestUri, x.RecordLocator))
            .ToListAsync(cancellationToken);
        return new(rows, count, processed, total);
    }

    private IQueryable<BicamMapRow> MapRows(long batchId) =>
        (from location in db.ProjectLocations.AsNoTracking()
         join project in db.Projects.AsNoTracking() on location.ProjectId equals project.Id
         join link in db.FactProjectLinks.AsNoTracking().Where(x => x.DecisionStatus == BicamRules.Confirmed && x.RelationshipType == BicamRules.SameProject)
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
         where fact.ImportBatchId == batchId && fact.FactKind == BicamRules.ProjectFactKind &&
               version.FiscalYear == BicamRules.FiscalYear && version.Stage == BicamRules.Stage
         select new BicamMapRow
         {
             FactId = fact.Id, LocationId = location.Id, Title = fact.Title, Latitude = location.Latitude,
             Longitude = location.Longitude, Amount = fact.Amount, AmountState = fact.AmountState,
             AreaId = location.GeographicAreaId, FactSourceUri = factRaw.RequestUri, FactRecordLocator = factObservation.RecordLocator,
             LocationSourceName = locationSource.Name, LocationSourceType = locationSource.SourceType,
             LocationSourceUri = locationRaw.RequestUri, LocationRecordLocator = locationObservation.RecordLocator,
             IdentityStatus = project.IdentityStatus, LocationType = location.LocationType, VerificationStatus = location.VerificationStatus,
             ConfirmedProjectCount = db.FactProjectLinks.Where(x => x.BudgetFactId == fact.Id && x.DecisionStatus == BicamRules.Confirmed &&
                 x.RelationshipType == BicamRules.SameProject).Select(x => x.ProjectId).Distinct().Count()
         }).Where(BicamRules.VerifiedLocation);
}
