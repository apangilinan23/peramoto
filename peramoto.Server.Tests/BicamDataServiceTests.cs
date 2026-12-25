using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using peramoto.Server.BetterGov;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class BicamDataServiceTests
{
    private const string OverviewJson = """
        {"meta":{"dataset":"bicam","fiscal_year":2027,"currency":"PHP","scale":"pesos","final":true,"notice":"Independent"},"data":{"title":"Budget","departments":[{"id":"department-of-health","name":"Health","bicam_php":284489938000}],"totals":{"programmed":{"bicam_php":4494082001000}}}}
        """;
    private const string DepartmentJson = """
        {"meta":{"dataset":"bicam","fiscal_year":2027,"currency":"PHP","scale":"pesos"},"data":{"id":"department-of-health","name":"Health","items":{"total":2,"returned":1,"offset":0},"rows":[{"id":"line:1","kind":"line","nep_php":0,"house_php":null,"bicam_php":10000000,"pdf_pages":{"bicam":"https://example.test/doc#page=1"}}]},"next_cursor":"a+/="}
        """;
    private const string ChangesJson = """
        {"meta":{"dataset":"bicam","fiscal_year":2027,"currency":"PHP","scale":"pesos"},"data":[{"seq":42,"at":"2026-12-23T06:12:28Z","item_id":"line:1","department_id":"department-of-health","change":"decided","bicam_php":10000000}],"next_cursor":null}
        """;

    [TestMethod]
    public async Task OverviewPreservesSourceBytesMetadataAndFingerprint()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(OverviewJson)));
        var service = CreateService(handler);

        var result = await service.GetOverviewAsync();

        Assert.AreEqual("/api/v1/bicam/2027", handler.LastUri!.AbsolutePath);
        Assert.IsNotNull(result.Envelope);
        Assert.AreEqual("Independent", result.Envelope.Meta.Notice);
        Assert.AreEqual(284489938000m, result.Envelope.Data.Departments[0].BicamPhp);
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(OverviewJson), result.RawBody);
        CollectionAssert.AreEqual(SHA256.HashData(result.RawBody!), result.ContentSha256);
    }

    [TestMethod]
    public async Task DepartmentEncodesCursorAndKeepsZeroDistinctFromNull()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(DepartmentJson)));
        var service = CreateService(handler);

        var result = await service.GetDepartmentAsync("department-of-health", new BicamDepartmentQuery(Limit: 1, Cursor: "a+/=", Changed: true, Search: "health & care"));

        var query = QueryHelpers.ParseQuery(handler.LastUri!.Query);
        Assert.AreEqual("a+/=", query["cursor"].ToString());
        Assert.AreEqual("health & care", query["q"].ToString());
        Assert.AreEqual("true", query["changed"].ToString());
        Assert.IsNotNull(result.Envelope);
        Assert.AreEqual("a+/=", result.Envelope.NextCursor);
        Assert.AreEqual(0m, result.Envelope.Data.Rows[0].NepPhp);
        Assert.IsNull(result.Envelope.Data.Rows[0].HousePhp);
        Assert.AreEqual(10000000m, result.Envelope.Data.Rows[0].BicamPhp);
    }

    [TestMethod]
    public async Task ChangesAcceptSequenceAndReturnTerminalCursor()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(ChangesJson)));
        var result = await CreateService(handler).GetChangesAsync(new BicamChangesQuery(Since: 41, Limit: 1));

        Assert.AreEqual("41", QueryHelpers.ParseQuery(handler.LastUri!.Query)["since"].ToString());
        Assert.IsNotNull(result.Envelope);
        Assert.AreEqual(42L, result.Envelope.Data[0].Seq);
        Assert.IsNull(result.Envelope.NextCursor);
    }

    [TestMethod]
    public async Task ConditionalRequestReturnsNotModifiedWithoutInventingBody()
    {
        var modified = new DateTimeOffset(2026, 12, 23, 6, 12, 28, TimeSpan.Zero);
        var handler = new StubHandler((request, _) =>
        {
            Assert.AreEqual("\"abc\"", request.Headers.IfNoneMatch.Single().ToString());
            Assert.AreEqual(modified, request.Headers.IfModifiedSince);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotModified));
        });

        var result = await CreateService(handler).GetOverviewAsync(new BicamValidators("\"abc\"", modified));

        Assert.AreEqual(304, result.StatusCode);
        Assert.IsNull(result.RawBody);
        Assert.IsNull(result.ContentSha256);
        Assert.IsNull(result.Envelope);
    }

    [TestMethod]
    public async Task TransientStatusIsRetriedButBadRequestIsNot()
    {
        var handler = new StubHandler((_, count) =>
        {
            if (count == 1)
            {
                var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);
                return Task.FromResult(response);
            }
            return Task.FromResult(JsonResponse(OverviewJson));
        });
        var result = await CreateService(handler).GetOverviewAsync();
        Assert.AreEqual(200, result.StatusCode);
        Assert.AreEqual(2, handler.Count);

        var bad = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)));
        var error = await Assert.ThrowsExactlyAsync<HttpRequestException>(() => CreateService(bad).GetOverviewAsync());
        Assert.AreEqual(HttpStatusCode.BadRequest, error.StatusCode);
        Assert.AreEqual(1, bad.Count);
    }

    [TestMethod]
    public async Task MissingCursorAndUnconditionalNotModifiedAreRejected()
    {
        var missingCursor = DepartmentJson.Replace(",\"next_cursor\":\"a+/=\"", "", StringComparison.Ordinal);
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(missingCursor)));
        var error = await Assert.ThrowsExactlyAsync<BicamInvalidPayloadException>(() => CreateService(handler).GetDepartmentAsync("department-of-health"));
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(missingCursor), error.Response.RawBody);

        var notModified = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotModified)));
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => CreateService(notModified).GetOverviewAsync());
    }

    [TestMethod]
    public void InvalidFiltersAreRejectedBeforeSending()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(OverviewJson)));
        var service = CreateService(handler);
        Assert.ThrowsExactly<ArgumentException>(() => service.GetDepartmentAsync(".."));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => service.GetDepartmentAsync("health", new BicamDepartmentQuery(Limit: 5001)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => service.GetChangesAsync(new BicamChangesQuery(Since: -1)));
        Assert.AreEqual(0, handler.Count);
    }

    [TestMethod]
    public async Task CancellationIsNotRetried()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var handler = new StubHandler((_, _) => Task.FromCanceled<HttpResponseMessage>(cts.Token));
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => CreateService(handler).GetOverviewAsync(cancellationToken: cts.Token));
        Assert.AreEqual(1, handler.Count);
    }

    private static BicamDataService CreateService(HttpMessageHandler handler) => new(
        new HttpClient(handler) { BaseAddress = new Uri("https://budget.bettergov.ph/api/v1/") },
        NullLogger<BicamDataService>.Instance);

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler(Func<HttpRequestMessage, int, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        public int Count { get; private set; }
        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            LastUri = request.RequestUri;
            return send(request, Count);
        }
    }
}
