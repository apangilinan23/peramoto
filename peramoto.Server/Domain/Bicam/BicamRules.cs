using System.Globalization;
using System.Linq.Expressions;

namespace peramoto.Server.Domain.Bicam;

public static class BicamRules
{
    public const int FiscalYear = 2027;
    public const string Stage = "Bicam";
    public const string ProjectFactKind = "Project";
    public const string Confirmed = "Confirmed";
    public const string SameProject = "SameProject";
    public const string Matched = "Matched";

    public static bool ValidPagination(long? afterId, long? batchId, int limit, string? q) =>
        !(afterId < 1 || batchId < 1) && (afterId is null || batchId is not null) && limit is >= 1 and <= 100 &&
        (q is null || q.Length <= 200);

    public static bool ValidBounds(decimal? south, decimal? north, decimal? west, decimal? east) =>
        south is not null && north is not null && west is not null && east is not null &&
        south >= -90 && north <= 90 && south <= north && west >= -180 && east <= 180 && west <= east;

    public static Expression<Func<BicamMapRow, bool>> VerifiedLocation => row =>
        row.IdentityStatus == Confirmed && row.LocationType == "Exact" && row.VerificationStatus == "Verified" &&
        row.Latitude != null && row.Longitude != null && row.ConfirmedProjectCount == 1;

    public static string Id(long value) => value.ToString(CultureInfo.InvariantCulture);
    public static string? Amount(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture);
    public static DateTimeOffset? AsUtc(DateTime? value) =>
        value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));
}

public enum BicamResultKind { Success, Invalid, Pending, Unavailable, Conflict, NotFound }

public sealed record BicamResult<T>(BicamResultKind Kind, T? Value = default, BicamSnapshotDto? Snapshot = null, string? Error = null)
{
    public static BicamResult<T> Success(T value) => new(BicamResultKind.Success, value);
    public static BicamResult<T> Invalid(string? error = null) => new(BicamResultKind.Invalid, Error: error);
    public static BicamResult<T>? CheckSnapshot(BicamSnapshotDto snapshot, long? batchId = null)
    {
        if (snapshot.BatchId is null)
            return new(snapshot.State == "Unavailable" ? BicamResultKind.Unavailable : BicamResultKind.Pending, Snapshot: snapshot);
        return batchId is not null && batchId != snapshot.BatchId
            ? new(BicamResultKind.Conflict, Error: "The published snapshot changed; restart pagination.") : null;
    }
}

public interface IBicamSyncRequest
{
    void Request();
}

public interface ILocalGazetteer
{
    IReadOnlyList<string> SuggestNames(string query, int limit);
    IReadOnlyList<GazetteerPlace> Find(string title);
}
