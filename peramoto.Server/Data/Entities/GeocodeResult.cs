namespace peramoto.Server.Data.Entities;

public sealed class GeocodeResult
{
    public long Id { get; set; }
    public long BudgetFactId { get; set; }
    public string? Query { get; set; }
    public byte[]? QueryHash { get; set; }
    public required string Status { get; set; }
    public string? ProviderUrl { get; set; }
    public byte[]? ResponseBody { get; set; }
    public DateTime? FetchedAtUtc { get; set; }
    public DateTime ProcessedAtUtc { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? DisplayName { get; set; }
    public string? OsmType { get; set; }
    public long? OsmId { get; set; }
    public string? Category { get; set; }
    public string? PlaceType { get; set; }
}
