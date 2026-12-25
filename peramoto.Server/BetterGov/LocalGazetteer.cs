using System.Text.Json;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.BetterGov;

public sealed class LocalGazetteer : ILocalGazetteer
{
    private readonly GazetteerIndex index;

    public LocalGazetteer(IWebHostEnvironment environment)
        : this(Load(Path.Combine(environment.ContentRootPath, "Data", "Gazetteer", "psgc-2026-q2.json")))
    {
    }

    public LocalGazetteer(IEnumerable<GazetteerPlace> places) => index = new(places);

    public IReadOnlyList<string> SuggestNames(string query, int limit) => index.SuggestNames(query, limit);
    public IReadOnlyList<GazetteerPlace> Find(string title) => index.Find(title);

    private static IReadOnlyList<GazetteerPlace> Load(string path)
    {
        using var stream = File.OpenRead(path);
        var data = JsonSerializer.Deserialize<GazetteerData>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("The local gazetteer is empty.");
        if (data.Places is null || data.Places.Count == 0 || data.Places.Any(p => string.IsNullOrWhiteSpace(p.Code) ||
            string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.Kind) || string.IsNullOrWhiteSpace(p.Region)))
            throw new InvalidDataException("The local gazetteer is invalid.");
        return data.Places;
    }

    private sealed record GazetteerData(List<GazetteerPlace> Places);
}
