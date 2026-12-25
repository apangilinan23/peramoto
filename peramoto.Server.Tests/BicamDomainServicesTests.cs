using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using peramoto.Server.Controllers;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class BicamDomainServicesTests
{
    [TestMethod]
    [DataRow(null, null, "Importing")]
    [DataRow(null, "Failed", "Unavailable")]
    [DataRow(null, "InProgress", "Importing")]
    [DataRow(7L, "Failed", "Stale")]
    [DataRow(7L, "InProgress", "Refreshing")]
    [DataRow(7L, "Unchanged", "Available")]
    public async Task SnapshotStateRetainsPublicationAndQueuesRefresh(long? batchId, string? outcome, string state)
    {
        var timestamp = new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Unspecified);
        var store = new TestStore { Snapshot = new(batchId, timestamp, timestamp, outcome) };
        var service = new BicamSnapshotService(store, store);
        var snapshot = await service.GetAsync(CancellationToken.None);
        Assert.AreEqual(batchId, snapshot.BatchId);
        Assert.AreEqual(state, snapshot.State);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero), snapshot.PublishedAtUtc);
        Assert.AreEqual(snapshot.PublishedAtUtc, snapshot.LastCheckedAtUtc);
        Assert.AreEqual(1, store.RefreshRequests);
    }

    [TestMethod]
    [DataRow(null, null, 202)]
    [DataRow(null, "Failed", 503)]
    public async Task ControllerPreservesSnapshotAvailabilityResponses(long? batchId, string? outcome, int status)
    {
        var store = new TestStore { Snapshot = new(batchId, null, null, outcome) };
        var snapshots = new BicamSnapshotService(store, store);
        var controller = new BicamController(snapshots, new BicamProjectService(store, snapshots),
            new BicamMapService(store, snapshots), new BicamGazetteerService(store, snapshots, new GazetteerIndex([])));
        var result = (ObjectResult)await controller.GetOverview(CancellationToken.None);
        Assert.AreEqual(status, result.StatusCode);
        Assert.IsInstanceOfType<BicamSnapshotDto>(result.Value);
        Assert.AreEqual(0, store.OverviewReads);
    }

    [TestMethod]
    public async Task ProjectPagePreservesCursorAmountsAndSourceEvidence()
    {
        var store = new TestStore
        {
            ProjectRows = [Row(10, "Zero", 0), Row(11, "Unknown"), Row(12, "Lookahead", 2.5m)]
        };
        var snapshots = new BicamSnapshotService(store, store);
        var service = new BicamProjectService(store, snapshots);
        var priorCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var first = await service.GetProjectsAsync(null, null, 2, null, CancellationToken.None);
            Assert.AreEqual(BicamResultKind.Success, first.Kind);
            var page = first.Value!;
            CollectionAssert.AreEqual(new[] { "10", "11" }, page.Items.Select(x => x.Id).ToArray());
            Assert.AreEqual("0.00", page.Items[0].AmountPhp);
            Assert.IsNull(page.Items[1].AmountPhp);
            Assert.AreEqual("Unknown", page.Items[1].AmountState);
            Assert.AreEqual("11", page.NextAfterId);
            Assert.AreEqual("https://source.example/projects", page.Items[0].SourceRequestUri);
            Assert.AreEqual("/data/rows/0", page.Items[0].SourceRecordLocator);
            var second = await service.GetProjectsAsync(11, 7, 2, null, CancellationToken.None);
            Assert.AreEqual("2.50", second.Value!.Items.Single().AmountPhp);
            Assert.IsNull(second.Value.NextAfterId);
        }
        finally
        {
            CultureInfo.CurrentCulture = priorCulture;
        }
    }

    [TestMethod]
    public async Task InvalidAndChangedSnapshotsDoNotReadProjectRepository()
    {
        var store = new TestStore();
        var snapshots = new BicamSnapshotService(store, store);
        var service = new BicamProjectService(store, snapshots);
        Assert.AreEqual(BicamResultKind.Invalid, (await service.GetProjectsAsync(1, null, 25, null, CancellationToken.None)).Kind);
        Assert.AreEqual(0, store.RefreshRequests);
        var conflict = await service.GetProjectsAsync(1, 8, 25, null, CancellationToken.None);
        Assert.AreEqual(BicamResultKind.Conflict, conflict.Kind);
        Assert.AreEqual("The published snapshot changed; restart pagination.", conflict.Error);
        store.Snapshot = new(null, null, null, "Failed");
        Assert.AreEqual(BicamResultKind.Unavailable, (await service.GetProjectAsync(1, CancellationToken.None)).Kind);
        Assert.AreEqual(0, store.ProjectReads);
    }

    [TestMethod]
    public async Task DetailReturnsDetachedEvidenceAndDistinguishesMissingProject()
    {
        var row = Row(10, "Clinic") with { Body = Encoding.UTF8.GetBytes("{\"data\":{\"rows\":[{\"id\":\"original\"}]}}") };
        var store = new TestStore { ProjectRows = [row] };
        var service = new BicamProjectService(store, new BicamSnapshotService(store, store));
        var result = await service.GetProjectAsync(10, CancellationToken.None);
        Assert.AreEqual("original", result.Value!.SourceRecord.GetProperty("id").GetString());
        Assert.AreEqual("10", result.Value.Project.Id);
        Assert.AreEqual(BicamResultKind.NotFound, (await service.GetProjectAsync(99, CancellationToken.None)).Kind);
    }

    [TestMethod]
    [DataRow("/data/rows/invalid", true)]
    [DataRow("/data/rows/-1", true)]
    [DataRow("/data/rows/1", true)]
    [DataRow("/other/0", true)]
    [DataRow("/data/rows/0", false)]
    public async Task DetailRejectsCorruptPublishedEvidence(string locator, bool hasBody)
    {
        var row = Row(10, "Clinic") with
        {
            RecordLocator = locator,
            Body = hasBody ? Encoding.UTF8.GetBytes("{\"data\":{\"rows\":[{}]}}") : null
        };
        var store = new TestStore { ProjectRows = [row] };
        var service = new BicamProjectService(store, new BicamSnapshotService(store, store));
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => service.GetProjectAsync(10, CancellationToken.None));
    }

    [TestMethod]
    public async Task OverviewRequiresEvidenceAndReturnsDetachedJson()
    {
        var store = new TestStore { OverviewBody = Encoding.UTF8.GetBytes("{\"total\":12}") };
        var service = new BicamSnapshotService(store, store);
        var result = await service.GetOverviewAsync(CancellationToken.None);
        Assert.AreEqual(12, result.Value!.SourceResponse.GetProperty("total").GetInt32());
        Assert.AreEqual("BetterGov.PH (independent provider)", result.Value.Attribution);
        store.OverviewBody = null;
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => service.GetOverviewAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task MapPageKeepsPrePaginationCountsCompositeCursorAndAgencyEvidence()
    {
        var store = new TestStore
        {
            MapData = new([MapRow(10, 20), MapRow(10, 21)],
                [new(10, 30, "Agency", "Implementing", "https://source.example/agency", "/agency/0")], 5, 3)
        };
        var service = new BicamMapService(store, new BicamSnapshotService(store, store));
        var result = await service.GetProjectsAsync(new BicamMapQuery { South = 0, North = 30, West = 100, East = 130, Limit = 1 }, CancellationToken.None);
        var page = result.Value!;
        Assert.AreEqual("5", page.PointCount);
        Assert.AreEqual("3", page.SourceRowCount);
        Assert.AreEqual("10", page.NextAfterFactId);
        Assert.AreEqual("20", page.NextAfterLocationId);
        Assert.AreEqual("0.00", page.Items.Single().AmountPhp);
        Assert.AreEqual("Exact", page.Items.Single().LocationType);
        Assert.AreEqual("Verified", page.Items.Single().VerificationStatus);
        Assert.AreEqual("https://source.example/agency", page.Items.Single().Agencies.Single().SourceRequestUri);
        store.MapData = new([MapRow(10, 21)], [], 5, 3);
        var last = await service.GetProjectsAsync(new BicamMapQuery
        {
            South = 0, North = 30, West = 100, East = 130, Limit = 1, BatchId = 7, AfterFactId = 10, AfterLocationId = 20
        }, CancellationToken.None);
        Assert.IsNull(last.Value!.NextAfterFactId);
        Assert.IsNull(last.Value.NextAfterLocationId);
    }

    [TestMethod]
    [DataRow("Confirmed", "Exact", "Verified", 1, true, true)]
    [DataRow("Pending", "Exact", "Verified", 1, true, false)]
    [DataRow("Confirmed", "Centroid", "Verified", 1, true, false)]
    [DataRow("Confirmed", "Exact", "Pending", 1, true, false)]
    [DataRow("Confirmed", "Exact", "Verified", 2, true, false)]
    [DataRow("Confirmed", "Exact", "Verified", 0, true, false)]
    [DataRow("Confirmed", "Exact", "Verified", 1, false, false)]
    public void MapEligibilityRequiresUnambiguousConfirmedIdentityAndVerifiedExactCoordinates(
        string identity, string location, string verification, int identities, bool coordinates, bool eligible)
    {
        var row = MapRow(10, 20, identity, location, verification, identities, coordinates);
        Assert.AreEqual(eligible, BicamRules.VerifiedLocation.Compile()(row));
    }

    [TestMethod]
    public async Task MapValidationAndConflictDoNotQueryRepository()
    {
        var store = new TestStore();
        var service = new BicamMapService(store, new BicamSnapshotService(store, store));
        var query = new BicamMapQuery { South = -90, North = 90, West = -180, East = 180, AfterFactId = 1, BatchId = 7 };
        Assert.AreEqual(BicamResultKind.Invalid, (await service.GetProjectsAsync(query, CancellationToken.None)).Kind);
        query.AfterLocationId = 1;
        query.BatchId = 8;
        Assert.AreEqual(BicamResultKind.Conflict, (await service.GetProjectsAsync(query, CancellationToken.None)).Kind);
        var candidate = new BicamMapCandidateQuery { South = 30, North = 0, West = 100, East = 130 };
        Assert.AreEqual(BicamResultKind.Invalid, (await service.GetCandidatesAsync(candidate, CancellationToken.None)).Kind);
        Assert.AreEqual(0, store.MapReads);
    }

    [TestMethod]
    public async Task CandidatePageRetainsUnverifiedClassificationCountsAndNullableTimestamp()
    {
        var row = new BicamCandidateRow(10, "Clinic", 14, 121, null, "Unknown", "City", "node", 99, "place", "city", null,
            "https://source.example/projects", "/data/rows/0");
        var store = new TestStore { CandidateData = new([row, row with { Id = 11 }], 4, 8, 10) };
        var service = new BicamMapService(store, new BicamSnapshotService(store, store));
        var result = await service.GetCandidatesAsync(new BicamMapCandidateQuery { South = 0, North = 30, West = 100, East = 130, Limit = 1 }, CancellationToken.None);
        var page = result.Value!;
        Assert.AreEqual("4", page.CandidateCount);
        Assert.AreEqual("8", page.ProcessedSourceRows);
        Assert.AreEqual("10", page.TotalSourceRows);
        Assert.AreEqual("10", page.NextAfterFactId);
        Assert.AreEqual("99", page.Items.Single().OsmId);
        Assert.IsNull(page.Items.Single().GeocodedAtUtc);
        Assert.AreEqual("Unverified", page.Items.Single().VerificationStatus);
        Assert.AreEqual("GeocodedCandidate", page.Items.Single().LocationType);
    }

    [TestMethod]
    public async Task GazetteerScansAcrossSparseChunksAndContinuesAfterLastReturnedMatch()
    {
        var store = new TestStore
        {
            ProjectRows = Enumerable.Range(1, 502).Select(id => Row(id, id is 500 or 502 ? "Baguio road" : "Unmatched road")).ToArray()
        };
        var service = new BicamGazetteerService(store, new BicamSnapshotService(store, store),
            new GazetteerIndex([new("1", "City of Baguio", "city", null, "CAR", 16, 120)]));
        var first = await service.GetSuggestionsAsync(null, null, 1, null, CancellationToken.None);
        Assert.AreEqual("500", first.Value!.Items.Single().Id);
        Assert.AreEqual("500", first.Value.NextAfterId);
        Assert.AreEqual(2, store.ProjectReads);
        var last = await service.GetSuggestionsAsync(500, 7, 1, null, CancellationToken.None);
        Assert.AreEqual("502", last.Value!.Items.Single().Id);
        Assert.IsNull(last.Value.NextAfterId);
        Assert.AreEqual("City of Baguio", last.Value.Items.Single().Places.Single().Name);
    }

    [TestMethod]
    public async Task CancellationAndRepositoryErrorsAreNotConvertedToSuccess()
    {
        var store = new TestStore();
        var service = new BicamProjectService(store, new BicamSnapshotService(store, store));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => service.GetProjectsAsync(null, null, 1, null, cancellation.Token));
        store.ProjectFailure = new InvalidOperationException("Repository unavailable");
        var failure = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.GetProjectsAsync(null, null, 1, null, CancellationToken.None));
        Assert.AreSame(store.ProjectFailure, failure);
    }

    private static BicamProjectRow Row(long id, string title, decimal? amount = null) =>
        new(id, title, amount, amount is null ? "Unknown" : "Known", "source-id", "https://source.example/projects", "/data/rows/0");

    private static BicamMapRow MapRow(long factId, long locationId, string identity = "Confirmed", string location = "Exact",
        string verification = "Verified", int identities = 1, bool coordinates = true) => new()
    {
        FactId = factId, LocationId = locationId, Title = "Clinic", Amount = 0, AmountState = "Known",
        Latitude = coordinates ? 14 : null, Longitude = coordinates ? 121 : null,
        FactSourceUri = "https://source.example/projects", FactRecordLocator = "/data/rows/0",
        LocationSourceName = "Independent", LocationSourceType = "Independent", LocationSourceUri = "https://source.example/location",
        LocationRecordLocator = "/location/0", IdentityStatus = identity, LocationType = location, VerificationStatus = verification,
        ConfirmedProjectCount = identities
    };

    private sealed class TestStore : IBicamUnitOfWork, IBicamSnapshotRepository, IBicamProjectRepository, IBicamMapRepository, IBicamSyncRequest
    {
        public IBicamSnapshotRepository Snapshots => this;
        public IBicamProjectRepository Projects => this;
        public IBicamMapRepository Map => this;
        public BicamSnapshotData Snapshot { get; set; } = new(7, null, null, "Succeeded");
        public IReadOnlyList<BicamProjectRow> ProjectRows { get; set; } = [];
        public BicamMapData MapData { get; set; } = new([], [], 0, 0);
        public BicamCandidateData CandidateData { get; set; } = new([], 0, 0, 0);
        public byte[]? OverviewBody { get; set; }
        public Exception? ProjectFailure { get; set; }
        public int RefreshRequests { get; private set; }
        public int ProjectReads { get; private set; }
        public int MapReads { get; private set; }
        public int OverviewReads { get; private set; }
        public void Request() => RefreshRequests++;

        public Task<BicamSnapshotData> GetAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Snapshot);
        }

        public Task<byte[]?> GetOverviewBodyAsync(long batchId, CancellationToken cancellationToken)
        {
            OverviewReads++;
            return Task.FromResult(OverviewBody);
        }

        public Task<IReadOnlyList<BicamProjectRow>> GetPageAsync(long batchId, long? afterId, int take, string? q, CancellationToken cancellationToken)
        {
            ProjectReads++;
            if (ProjectFailure is not null) throw ProjectFailure;
            IReadOnlyList<BicamProjectRow> rows = ProjectRows.Where(x => x.Id > (afterId ?? 0) &&
                (string.IsNullOrWhiteSpace(q) || x.Title.Contains(q))).OrderBy(x => x.Id).Take(take).ToArray();
            return Task.FromResult(rows);
        }

        public Task<BicamProjectRow?> GetAsync(long batchId, long id, CancellationToken cancellationToken)
        {
            ProjectReads++;
            return Task.FromResult(ProjectRows.SingleOrDefault(x => x.Id == id));
        }

        public Task<BicamMapData> GetProjectsAsync(long batchId, BicamMapQuery query, CancellationToken cancellationToken)
        {
            MapReads++;
            return Task.FromResult(MapData);
        }

        public Task<BicamMapFilterData> GetFiltersAsync(long batchId, CancellationToken cancellationToken) =>
            Task.FromResult(new BicamMapFilterData([], []));

        public Task<BicamCandidateData> GetCandidatesAsync(long batchId, BicamMapCandidateQuery query, CancellationToken cancellationToken)
        {
            MapReads++;
            return Task.FromResult(CandidateData);
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Read services must not save changes.");
    }
}
