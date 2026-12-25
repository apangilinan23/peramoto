using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace peramoto.Server.BetterGov;

public sealed class NominatimClient(HttpClient client)
{
    public Uri BaseAddress => client.BaseAddress ?? throw new InvalidOperationException("Nominatim base URL is not configured.");

    public static Uri ValidateBaseAddress(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
            !uri.AbsolutePath.EndsWith('/'))
            throw new InvalidOperationException("Geocoding:BaseUrl must be an absolute HTTP(S) URL ending in /, without credentials, query or fragment.");
        if (uri.Host.Equals("nominatim.openstreetmap.org", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.EndsWith(".nominatim.openstreetmap.org", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Geocoding requires a self-hosted Nominatim instance, not the public OSM service.");
        return uri;
    }

    public async Task<NominatimResult> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var uri = QueryHelpers.AddQueryString(new Uri(BaseAddress, "search").AbsoluteUri, new Dictionary<string, string?>
        {
            ["q"] = query,
            ["format"] = "jsonv2",
            ["addressdetails"] = "1",
            ["countrycodes"] = "ph",
            ["limit"] = "1"
        });
        using var response = await client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        using var document = JsonDocument.Parse(body);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Nominatim returned an invalid search response.");
        if (document.RootElement.GetArrayLength() == 0)
            return new NominatimResult(body, null, null, null, null, null, null, null);
        var item = document.RootElement[0];
        if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("lat", out var lat) || !item.TryGetProperty("lon", out var lon) ||
            lat.ValueKind != JsonValueKind.String || lon.ValueKind != JsonValueKind.String ||
            !decimal.TryParse(lat.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) ||
            !decimal.TryParse(lon.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude) ||
            latitude is < -90 or > 90 || longitude is < -180 or > 180)
            throw new InvalidDataException("Nominatim returned invalid coordinates.");
        var osmId = item.TryGetProperty("osm_id", out var id) && id.TryGetInt64(out var number) && number > 0 ? number : (long?)null;
        return new NominatimResult(body, latitude, longitude, OptionalString(item, "display_name", 2000),
            OptionalString(item, "osm_type", 20), osmId, OptionalString(item, "category", 100), OptionalString(item, "type", 100));
    }

    private static string? OptionalString(JsonElement item, string name, int maximum)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) throw new InvalidDataException($"Nominatim returned an invalid {name}.");
        var text = value.GetString();
        if (text?.Length > maximum) throw new InvalidDataException($"Nominatim returned an oversized {name}.");
        return text;
    }
}

public sealed record NominatimResult(byte[] Body, decimal? Latitude, decimal? Longitude, string? DisplayName,
    string? OsmType, long? OsmId, string? Category, string? PlaceType);
