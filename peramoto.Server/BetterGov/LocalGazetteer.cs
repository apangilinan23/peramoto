using System.Globalization;
using System.Text;
using System.Text.Json;

namespace peramoto.Server.BetterGov;

public sealed record GazetteerPlace(string Code, string Name, string Kind, string? Province, string Region,
    decimal? Latitude, decimal? Longitude);

public sealed class LocalGazetteer
{
    private readonly Dictionary<string, List<GazetteerPlace>> aliases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> searchAliases = new(StringComparer.Ordinal);
    private readonly int maxTokens;

    public LocalGazetteer(IWebHostEnvironment environment)
        : this(Load(Path.Combine(environment.ContentRootPath, "Data", "Gazetteer", "psgc-2026-q2.json")))
    {
    }

    public LocalGazetteer(IEnumerable<GazetteerPlace> places)
    {
        var longest = 1;
        foreach (var place in places)
        {
            var names = new HashSet<string>(StringComparer.Ordinal) { place.Name };
            var searchName = place.Name;
            if (place.Kind == "city")
            {
                if (place.Name.StartsWith("City of ", StringComparison.OrdinalIgnoreCase))
                    names.Add(searchName = place.Name[8..]);
                if (place.Name.EndsWith(" City", StringComparison.OrdinalIgnoreCase))
                    names.Add(searchName = place.Name[..^5]);
            }
            foreach (var name in names)
            {
                var key = Normalize(name);
                if (key.Length == 0) continue;
                searchAliases.TryAdd(key, searchName);
                if (!aliases.TryGetValue(key, out var matches)) aliases[key] = matches = [];
                if (!matches.Any(x => x.Code == place.Code)) matches.Add(place);
                longest = Math.Max(longest, key.Count(c => c == ' ') + 1);
            }
        }
        maxTokens = longest;
    }

    public IReadOnlyList<string> SuggestNames(string query, int limit)
    {
        var prefix = Normalize(query);
        if (prefix.Length == 0) return [];
        return searchAliases
            .Where(item => item.Key.StartsWith(prefix, StringComparison.Ordinal))
            .Select(item => item.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToArray();
    }

    public IReadOnlyList<GazetteerPlace> Find(string title)
    {
        var words = Normalize(title).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var found = new Dictionary<string, GazetteerPlace>(StringComparer.Ordinal);
        for (var start = 0; start < words.Length; start++)
        {
            var key = new StringBuilder();
            for (var length = 1; length <= maxTokens && start + length <= words.Length; length++)
            {
                if (length > 1) key.Append(' ');
                key.Append(words[start + length - 1]);
                if (!aliases.TryGetValue(key.ToString(), out var matches)) continue;
                foreach (var place in matches) found.TryAdd(place.Code, place);
            }
        }
        return found.Values.OrderBy(x => x.Name, StringComparer.Ordinal).ThenBy(x => x.Code, StringComparer.Ordinal).ToArray();
    }

    private static string Normalize(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var c in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) result.Append(char.ToUpperInvariant(c));
            else if (result.Length > 0 && result[^1] != ' ') result.Append(' ');
        }
        return result.ToString().Trim();
    }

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
