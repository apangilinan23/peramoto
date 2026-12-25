using System.Net;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using peramoto.Server.BetterGov;

namespace peramoto.Server.Tests;

[TestClass]
public sealed class NominatimClientTests
{
    [TestMethod]
    public async Task SearchEncodesSourceTextAndPreservesUnverifiedProviderResponse()
    {
        const string body = "[{\"lat\":\"14.500000\",\"lon\":\"121.000000\",\"display_name\":\"Example road\",\"osm_type\":\"way\",\"osm_id\":42,\"category\":\"highway\",\"type\":\"road\"}]";
        var handler = new StubHandler(body);
        var client = new NominatimClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8080/") });
        var result = await client.SearchAsync("Road & town", CancellationToken.None);
        Assert.AreEqual("/search", handler.Uri!.AbsolutePath);
        var query = QueryHelpers.ParseQuery(handler.Uri.Query);
        Assert.AreEqual("Road & town", query["q"].ToString());
        Assert.AreEqual("ph", query["countrycodes"].ToString());
        Assert.AreEqual(14.5m, result.Latitude);
        Assert.AreEqual("road", result.PlaceType);
        CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(body), result.Body);
    }

    [TestMethod]
    public async Task NoMatchAndInvalidCoordinatesAreNotTreatedAsLocations()
    {
        var empty = new NominatimClient(new HttpClient(new StubHandler("[]")) { BaseAddress = new Uri("http://localhost:8080/") });
        var result = await empty.SearchAsync("Unknown location", CancellationToken.None);
        Assert.IsNull(result.Latitude);
        var invalid = new NominatimClient(new HttpClient(new StubHandler("[{\"lat\":\"999\",\"lon\":\"121\"}]")) { BaseAddress = new Uri("http://localhost:8080/") });
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => invalid.SearchAsync("Unknown location", CancellationToken.None));
    }

    [TestMethod]
    public void RequiresExplicitSelfHostedEndpoint()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => NominatimClient.ValidateBaseAddress("https://nominatim.openstreetmap.org/"));
        Assert.ThrowsExactly<InvalidOperationException>(() => NominatimClient.ValidateBaseAddress("http://user:password@localhost/"));
        Assert.ThrowsExactly<InvalidOperationException>(() => NominatimClient.ValidateBaseAddress("http://localhost:8080/service"));
        Assert.AreEqual("http://localhost:8080/", NominatimClient.ValidateBaseAddress("http://localhost:8080/").AbsoluteUri);
    }

    private sealed class StubHandler(string body) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
