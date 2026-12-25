using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using peramoto.Server.BetterGov;
using peramoto.Server.Controllers;
using peramoto.Server.Data;
using peramoto.Server.Data.Entities;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class BicamSqlIntegrationTests
{
    [TestMethod]
    public async Task SingularTableMigrationPreservesExistingDataAndRelationships()
    {
        var configured = Environment.GetEnvironmentVariable("PERAMOTO_SQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(configured))
        {
            Assert.Inconclusive("Set PERAMOTO_SQL_TEST_CONNECTION to a SQL Server instance where temporary test databases may be created.");
            return;
        }
        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = "PeramotoTest_" + Guid.NewGuid().ToString("N"),
            Pooling = false
        };
        var options = new DbContextOptionsBuilder<PeramotoDbContext>().UseSqlServer(builder.ConnectionString).Options;
        await using var db = new PeramotoDbContext(options);
        try
        {
            var migrator = db.GetService<IMigrator>();
            const string previous = "20261225002654_AllowLongBudgetFactTitles";
            await migrator.MigrateAsync(previous);
            await db.Database.ExecuteSqlRawAsync("INSERT INTO [DataSources] ([Name], [SourceType]) VALUES (N'Migration evidence', N'Independent')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO [SourceDatasets] ([DataSourceId], [DatasetKey], [FiscalYear]) SELECT [Id], N'test', 2027 FROM [DataSources] WHERE [Name] = N'Migration evidence'");
            await migrator.MigrateAsync();
            var source = await db.DataSources.SingleAsync(x => x.Name == "Migration evidence");
            Assert.IsTrue(await db.SourceDatasets.AnyAsync(x => x.DataSourceId == source.Id && x.DatasetKey == "test"));
            db.ChangeTracker.Clear();
            await migrator.MigrateAsync(previous);
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM [DataSources] AS s INNER JOIN [SourceDatasets] AS d ON d.DataSourceId = s.Id WHERE s.Name = N'Migration evidence' AND d.DatasetKey = N'test'";
            Assert.AreEqual(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
            await db.Database.CloseConnectionAsync();
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [TestMethod]
    public async Task PublishesCompleteSnapshotsAndRetainsLastGoodDataOnFailure()
    {
        var configured = Environment.GetEnvironmentVariable("PERAMOTO_SQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(configured))
        {
            Assert.Inconclusive("Set PERAMOTO_SQL_TEST_CONNECTION to a SQL Server instance where temporary test databases may be created.");
            return;
        }
        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = "PeramotoTest_" + Guid.NewGuid().ToString("N"),
            Pooling = false
        };
        var options = new DbContextOptionsBuilder<PeramotoDbContext>().UseSqlServer(builder.ConnectionString).Options;
        await using var db = new PeramotoDbContext(options);
        var created = false;
        try
        {
            created = await db.Database.EnsureCreatedAsync();
            Assert.IsTrue(created, "The isolated test database was not created.");
            var handler = new StubHandler();
            using var http = new HttpClient(handler) { BaseAddress = new Uri("https://budget.bettergov.ph/api/v1/") };
            var api = new BicamDataService(http, NullLogger<BicamDataService>.Instance);
            var importer = new BicamImportService(db, api, NullLogger<BicamImportService>.Instance);

            await importer.SynchronizeIfDueAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            var publication = await db.DatasetPublications.SingleAsync();
            var batchId = publication.ActiveImportBatchId;
            Assert.IsNotNull(batchId);
            var facts = await db.BudgetFacts.Where(x => x.ImportBatchId == batchId).ToListAsync();
            Assert.AreEqual(12, facts.Count);
            Assert.AreEqual(8, facts.Count(x => x.FactKind == "Project" && x.ParentBudgetFactId != null));
            Assert.IsTrue(facts.Any(x => x.Title.Length == 1201));
            Assert.AreEqual(4, await db.RawResponses.CountAsync(x => x.ImportBatchId == batchId));
            Assert.AreEqual(3, await db.SourceObservations.CountAsync());

            var controller = new BicamController(db, new BicamSyncQueue());
            var first = (OkObjectResult)await controller.GetProjects(null, null, 1, null);
            var page = (BicamProjectsDto)first.Value!;
            Assert.AreEqual(1, page.Items.Count);
            Assert.IsNotNull(page.NextAfterId);
            var second = (OkObjectResult)await controller.GetProjects(long.Parse(page.NextAfterId), batchId, 1, null);
            Assert.AreEqual(1, ((BicamProjectsDto)second.Value!).Items.Count);
            Assert.IsInstanceOfType<ConflictObjectResult>(await controller.GetProjects(long.Parse(page.NextAfterId), batchId + 1, 1, null));
            var detail = (OkObjectResult)await controller.GetProject(long.Parse(page.Items[0].Id), CancellationToken.None);
            Assert.AreEqual("child", ((BicamProjectDetailDto)detail.Value!).SourceRecord.GetProperty("id").GetString());

            var hospitalId = long.Parse(((BicamProjectsDto)second.Value!).Items[0].Id);
            var hospital = await db.BudgetFacts.SingleAsync(x => x.Id == hospitalId);
            db.BudgetFacts.Add(new BudgetFact { ImportBatchId = hospital.ImportBatchId, BudgetVersionId = hospital.BudgetVersionId,
                ParentBudgetFactId = hospital.ParentBudgetFactId, SourceObservationId = hospital.SourceObservationId,
                FactKind = hospital.FactKind, Title = hospital.Title, Amount = hospital.Amount, AmountState = hospital.AmountState, CurrencyCode = hospital.CurrencyCode });
            await db.SaveChangesAsync();
            var geocodeHandler = new GeocodeHandler();
            using var geocodeHttp = new HttpClient(geocodeHandler) { BaseAddress = new Uri("http://localhost:8080/") };
            var geocoding = new BicamGeocodingService(db, new NominatimClient(geocodeHttp));
            Assert.IsTrue(await geocoding.ProcessNextAsync(CancellationToken.None));
            var inProgress = geocoding.ProcessNextAsync(CancellationToken.None);
            try
            {
                await geocodeHandler.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
                await using var otherDb = new PeramotoDbContext(options);
                var otherGeocoder = new BicamGeocodingService(otherDb, new NominatimClient(geocodeHttp));
                Assert.IsFalse(await otherGeocoder.ProcessNextAsync(CancellationToken.None));
                Assert.AreEqual(1, geocodeHandler.Count);
            }
            finally
            {
                geocodeHandler.Release.TrySetResult();
                Assert.IsTrue(await inProgress);
            }
            Assert.IsTrue(await geocoding.ProcessNextAsync(CancellationToken.None));
            Assert.IsFalse(await geocoding.ProcessNextAsync(CancellationToken.None));
            Assert.AreEqual(1, geocodeHandler.Count);
            Assert.AreEqual(1, await db.GeocodeResults.CountAsync(x => x.Status == "Unsupported"));
            Assert.AreEqual(2, await db.GeocodeResults.CountAsync(x => x.Status == "Matched" && x.ResponseBody != null));
            var candidateQuery = new BicamMapCandidateQuery { South = 0, North = 30, West = 100, East = 130, Limit = 1 };
            var candidates = (BicamMapCandidatesDto)((OkObjectResult)await controller.GetMapCandidates(candidateQuery, CancellationToken.None)).Value!;
            Assert.AreEqual("2", candidates.CandidateCount);
            Assert.AreEqual("3", candidates.ProcessedSourceRows);
            Assert.AreEqual("Unverified", candidates.Items.Single().VerificationStatus);
            Assert.AreEqual("GeocodedCandidate", candidates.Items.Single().LocationType);
            Assert.AreEqual("Hospital", candidates.Items.Single().Title);
            Assert.IsNotNull(candidates.NextAfterFactId);
            candidateQuery.BatchId = batchId;
            candidateQuery.AfterFactId = long.Parse(candidates.NextAfterFactId);
            var moreCandidates = (BicamMapCandidatesDto)((OkObjectResult)await controller.GetMapCandidates(candidateQuery, CancellationToken.None)).Value!;
            Assert.AreEqual(1, moreCandidates.Items.Count);
            candidateQuery.BatchId = batchId + 1;
            Assert.IsInstanceOfType<ConflictObjectResult>(await controller.GetMapCandidates(candidateQuery, CancellationToken.None));

            var gazetteer = new LocalGazetteer(new[] { new GazetteerPlace("1", "Hospital", "city", null, "Test", 14, 121) });
            var suggestions = (BicamGazetteerSuggestionsDto)((OkObjectResult)await controller.GetGazetteerSuggestions(gazetteer, null, batchId, 1, "Hospital")).Value!;
            Assert.AreEqual(1, suggestions.Items.Count);
            Assert.AreEqual("Hospital", suggestions.Items[0].Places.Single().Name);
            Assert.IsNotNull(suggestions.NextAfterId);
            var nextSuggestions = (BicamGazetteerSuggestionsDto)((OkObjectResult)await controller.GetGazetteerSuggestions(gazetteer, long.Parse(suggestions.NextAfterId), batchId, 1, "Hospital")).Value!;
            Assert.AreEqual(1, nextSuggestions.Items.Count);
            Assert.AreNotEqual(suggestions.Items[0].Id, nextSuggestions.Items[0].Id);
            Assert.IsNull(nextSuggestions.NextAfterId);
            Assert.IsInstanceOfType<ConflictObjectResult>(await controller.GetGazetteerSuggestions(gazetteer, null, batchId + 1, 1, "Hospital"));

            var fact = await db.BudgetFacts.SingleAsync(x => x.Id == long.Parse(page.Items[0].Id));
            var project = new Project { CanonicalName = "Example", IdentityStatus = "Confirmed" };
            var region = new GeographicArea { Name = "Example region", AreaType = "Region" };
            var agency = new Agency { Name = "Example agency", AgencyType = "Government" };
            db.AddRange(project, region, agency);
            await db.SaveChangesAsync();
            var province = new GeographicArea { Name = "Example province", AreaType = "Province", ParentAreaId = region.Id };
            db.GeographicAreas.Add(province);
            await db.SaveChangesAsync();
            var area = new GeographicArea { Name = "Example municipality", AreaType = "Municipality", ParentAreaId = province.Id };
            db.GeographicAreas.Add(area);
            await db.SaveChangesAsync();
            db.FactProjectLinks.AddRange(
                new FactProjectLink { BudgetFactId = fact.Id, ProjectId = project.Id, RelationshipType = "SameProject", DecisionStatus = "Confirmed" },
                new FactProjectLink { BudgetFactId = fact.Id, ProjectId = project.Id, RelationshipType = "SameProject", DecisionStatus = "Confirmed" });
            db.FactAgencies.Add(new FactAgency { BudgetFactId = fact.Id, AgencyId = agency.Id, Role = "Implementing", AttributionMethod = "Source", SourceObservationId = fact.SourceObservationId });
            db.ProjectLocations.AddRange(
                new ProjectLocation { ProjectId = project.Id, GeographicAreaId = area.Id, Latitude = 14, Longitude = 121, LocationType = "Exact", VerificationStatus = "Verified", SourceObservationId = fact.SourceObservationId },
                new ProjectLocation { ProjectId = project.Id, GeographicAreaId = area.Id, Latitude = 15, Longitude = 122, LocationType = "Exact", VerificationStatus = "Verified", SourceObservationId = fact.SourceObservationId },
                new ProjectLocation { ProjectId = project.Id, GeographicAreaId = area.Id, Latitude = 16, Longitude = 123, LocationType = "Exact", VerificationStatus = "Pending", SourceObservationId = fact.SourceObservationId },
                new ProjectLocation { ProjectId = project.Id, GeographicAreaId = area.Id, Latitude = 17, Longitude = 124, LocationType = "Centroid", VerificationStatus = "Verified", SourceObservationId = fact.SourceObservationId });
            await db.SaveChangesAsync();

            var bounds = new BicamMapQuery { South = 0, North = 30, West = 100, East = 130, Limit = 1, AgencyId = agency.Id, AreaId = region.Id };
            var mapped = (BicamMapPageDto)((OkObjectResult)await controller.GetMapProjects(bounds, CancellationToken.None)).Value!;
            Assert.AreEqual("2", mapped.PointCount);
            Assert.AreEqual("1", mapped.SourceRowCount);
            Assert.AreEqual("4.00", mapped.Items[0].AmountPhp);
            Assert.AreEqual("BetterGov.PH", mapped.Items[0].LocationSourceName);
            Assert.AreEqual("Independent", mapped.Items[0].LocationSourceType);
            Assert.AreEqual("Exact", mapped.Items[0].LocationType);
            Assert.AreEqual("Verified", mapped.Items[0].VerificationStatus);
            Assert.AreEqual("Example agency", mapped.Items[0].Agencies.Single().Name);
            Assert.AreEqual(mapped.Items[0].SourceRequestUri, mapped.Items[0].Agencies.Single().SourceRequestUri);
            Assert.IsNotNull(mapped.NextAfterFactId);
            Assert.IsNotNull(mapped.NextAfterLocationId);
            bounds.BatchId = batchId;
            bounds.AfterFactId = long.Parse(mapped.NextAfterFactId);
            bounds.AfterLocationId = long.Parse(mapped.NextAfterLocationId);
            var mappedNext = (BicamMapPageDto)((OkObjectResult)await controller.GetMapProjects(bounds, CancellationToken.None)).Value!;
            Assert.AreEqual(1, mappedNext.Items.Count);
            Assert.AreNotEqual(mapped.Items[0].LocationId, mappedNext.Items[0].LocationId);
            Assert.IsNull(mappedNext.NextAfterFactId);
            bounds.BatchId = batchId + 1;
            Assert.IsInstanceOfType<ConflictObjectResult>(await controller.GetMapProjects(bounds, CancellationToken.None));
            Assert.IsInstanceOfType<BadRequestObjectResult>(await controller.GetMapProjects(new BicamMapQuery(), CancellationToken.None));
            var filters = (BicamMapFiltersDto)((OkObjectResult)await controller.GetMapFilters(CancellationToken.None)).Value!;
            CollectionAssert.AreEquivalent(new[] { "Example region", "Example province", "Example municipality" }, filters.Areas.Select(x => x.Name).ToArray());
            Assert.AreEqual("Example agency", filters.Agencies.Single().Name);
            var restricted = new BicamMapQuery { South = 14.5m, North = 30, West = 100, East = 130, AreaId = province.Id };
            var restrictedPage = (BicamMapPageDto)((OkObjectResult)await controller.GetMapProjects(restricted, CancellationToken.None)).Value!;
            Assert.AreEqual("1", restrictedPage.PointCount);
            Assert.AreEqual(15m, restrictedPage.Items.Single().Latitude);
            restricted.Q = "not present";
            Assert.AreEqual("0", ((BicamMapPageDto)((OkObjectResult)await controller.GetMapProjects(restricted, CancellationToken.None)).Value!).PointCount);

            var competingProject = new Project { CanonicalName = "Competing match", IdentityStatus = "Confirmed" };
            db.Projects.Add(competingProject);
            await db.SaveChangesAsync();
            var competingLink = new FactProjectLink { BudgetFactId = fact.Id, ProjectId = competingProject.Id, RelationshipType = "SameProject", DecisionStatus = "Confirmed" };
            db.FactProjectLinks.Add(competingLink);
            await db.SaveChangesAsync();
            bounds.BatchId = batchId;
            bounds.AfterFactId = null;
            bounds.AfterLocationId = null;
            var ambiguous = (BicamMapPageDto)((OkObjectResult)await controller.GetMapProjects(bounds, CancellationToken.None)).Value!;
            Assert.AreEqual("0", ambiguous.PointCount);
            db.FactProjectLinks.Remove(competingLink);
            await db.SaveChangesAsync();

            var requests = handler.Count;
            await importer.SynchronizeIfDueAsync(CancellationToken.None);
            Assert.AreEqual(requests, handler.Count);
            var history = await db.DataSyncHistory.SingleAsync();
            history.StartedAtUtc = DateTime.UtcNow.AddHours(-2);
            history.FinishedAtUtc = DateTime.UtcNow.AddHours(-1);
            await db.SaveChangesAsync();
            await importer.SynchronizeIfDueAsync(CancellationToken.None);
            Assert.AreEqual(requests + 1, handler.Count);
            Assert.AreEqual(1, await db.DataSyncHistory.CountAsync(x => x.Outcome == "Unchanged"));

            var last = await db.DataSyncHistory.OrderByDescending(x => x.Id).FirstAsync();
            last.StartedAtUtc = DateTime.UtcNow.AddHours(-2);
            last.FinishedAtUtc = DateTime.UtcNow.AddHours(-1);
            handler.Fail = true;
            await db.SaveChangesAsync();
            await Assert.ThrowsExactlyAsync<HttpRequestException>(() => importer.SynchronizeIfDueAsync(CancellationToken.None));
            db.ChangeTracker.Clear();
            Assert.AreEqual(batchId, (await db.DatasetPublications.SingleAsync()).ActiveImportBatchId);
            Assert.IsTrue(await db.DataSyncHistory.AnyAsync(x => x.Outcome == "Failed"));

            var previousFailure = await db.DataSyncHistory.OrderByDescending(x => x.Id).FirstAsync();
            previousFailure.StartedAtUtc = DateTime.UtcNow.AddMinutes(-11);
            previousFailure.FinishedAtUtc = DateTime.UtcNow.AddMinutes(-10);
            var activePublication = await db.DatasetPublications.SingleAsync();
            activePublication.PublishedAtUtc = DateTime.UtcNow.AddHours(-25);
            handler.Fail = false;
            handler.OverviewCount = 0;
            handler.ChangeEndingOverview = true;
            await db.SaveChangesAsync();
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => importer.SynchronizeIfDueAsync(CancellationToken.None));
            db.ChangeTracker.Clear();
            Assert.AreEqual(batchId, (await db.DatasetPublications.SingleAsync()).ActiveImportBatchId);
            var inconsistentBatch = await db.ImportBatches.OrderByDescending(x => x.Id).FirstAsync();
            Assert.AreEqual("Failed", inconsistentBatch.Status);
            var overviewResponses = await db.RawResponses.Where(x => x.ImportBatchId == inconsistentBatch.Id && x.RequestUri == BicamImportService.OverviewUrl).OrderBy(x => x.Id).ToListAsync();
            Assert.AreEqual(2, overviewResponses.Count);
            StringAssert.Contains(Encoding.UTF8.GetString(overviewResponses[1].Body!), "FY2027 changed");
            handler.ChangeEndingOverview = false;

            var failed = await db.DataSyncHistory.OrderByDescending(x => x.Id).FirstAsync();
            failed.StartedAtUtc = DateTime.UtcNow.AddMinutes(-11);
            failed.FinishedAtUtc = DateTime.UtcNow.AddMinutes(-10);
            await db.SaveChangesAsync();
            handler.Fail = false;
            handler.Hold = true;
            var countBeforeLock = handler.Count;
            var firstSync = importer.SynchronizeIfDueAsync(CancellationToken.None);
            try
            {
                await handler.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
                await using var otherDb = new PeramotoDbContext(options);
                var otherImporter = new BicamImportService(otherDb, api, NullLogger<BicamImportService>.Instance);
                await otherImporter.SynchronizeIfDueAsync(CancellationToken.None);
                Assert.AreEqual(countBeforeLock + 1, handler.Count);
            }
            finally
            {
                handler.Release.TrySetResult();
                await firstSync;
            }
        }
        finally
        {
            if (created) await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class GeocodeHandler : HttpMessageHandler
    {
        public int Count { get; private set; }
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            Started.TrySetResult();
            await Release.Task.WaitAsync(cancellationToken);
            const string body = "[{\"lat\":\"14.5\",\"lon\":\"121\",\"display_name\":\"Example hospital\",\"osm_type\":\"node\",\"osm_id\":42,\"category\":\"amenity\",\"type\":\"hospital\"}]";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private const string Meta = "\"meta\":{\"dataset\":\"bicam\",\"fiscal_year\":2027,\"currency\":\"PHP\",\"scale\":\"pesos\"}";
        public int Count { get; private set; }
        public int OverviewCount { get; set; }
        public bool Fail { get; set; }
        public bool Hold { get; set; }
        public bool ChangeEndingOverview { get; set; }
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            if (Hold)
            {
                Started.TrySetResult();
                await Release.Task.WaitAsync(cancellationToken);
            }
            if (Fail) return new HttpResponseMessage(HttpStatusCode.BadRequest);
            string body;
            if (request.RequestUri!.AbsolutePath.EndsWith("/bicam/2027", StringComparison.Ordinal))
            {
                OverviewCount++;
                var title = ChangeEndingOverview && OverviewCount > 1 ? "FY2027 changed" : "FY2027";
                body = "{" + Meta + ",\"data\":{\"title\":\"" + title + "\",\"departments\":[{\"id\":\"health\",\"name\":\"Health\"}],\"totals\":{}}}";
            }
            else if (!request.RequestUri.Query.Contains("cursor=", StringComparison.Ordinal))
                body = "{" + Meta + ",\"data\":{\"id\":\"health\",\"name\":\"Health\",\"items\":{\"total\":3,\"returned\":1,\"offset\":0},\"rows\":[{\"id\":\"parent\",\"kind\":\"line\",\"headings\":[\"Program\"],\"nep_php\":1,\"house_php\":2,\"senate_php\":3,\"bicam_php\":4}]},\"next_cursor\":\"second\"}";
            else
                body = "{" + Meta + ",\"data\":{\"id\":\"health\",\"name\":\"Health\",\"items\":{\"total\":3,\"returned\":2,\"offset\":1},\"rows\":[{\"id\":\"child\",\"kind\":\"project\",\"parent_id\":\"parent\",\"title\":\"" + new string('x', 1201) + "\",\"nep_php\":0,\"house_php\":2,\"senate_php\":3,\"bicam_php\":4},{\"id\":\"child2\",\"kind\":\"project\",\"parent_id\":\"parent\",\"title\":\"Hospital\",\"bicam_php\":5}]},\"next_cursor\":null}";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
