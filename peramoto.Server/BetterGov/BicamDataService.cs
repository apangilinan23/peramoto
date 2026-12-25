using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace peramoto.Server.BetterGov;

public sealed class BicamDataService(HttpClient client, ILogger<BicamDataService> logger)
{
    private const int MaxAttempts = 3;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public Task<BicamResponse<BicamOverview>> GetOverviewAsync(
        BicamValidators? validators = null, CancellationToken cancellationToken = default) =>
        GetAsync<BicamOverview>("bicam/2027", false, validators, cancellationToken);

    public Task<BicamResponse<BicamDepartmentPage>> GetDepartmentAsync(
        string departmentId, BicamDepartmentQuery? query = null,
        BicamValidators? validators = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(departmentId);
        if (departmentId is "." or ".." || departmentId.Any(c => c is '/' or '\\' || char.IsControl(c)))
            throw new ArgumentException("Department ID must be a single path segment.", nameof(departmentId));

        query ??= new BicamDepartmentQuery();
        ValidateLimit(query.Limit, 5000);
        if (query.Differ is not null and not ("nep-house" or "house-senate"))
            throw new ArgumentException("Differ must be 'nep-house' or 'house-senate'.", nameof(query));

        var parameters = new Dictionary<string, string?>
        {
            ["limit"] = query.Limit?.ToString(CultureInfo.InvariantCulture),
            ["cursor"] = query.Cursor,
            ["senate_status"] = query.SenateStatus,
            ["bicam_move"] = query.BicamMove,
            ["changed"] = query.Changed?.ToString().ToLowerInvariant(),
            ["differ"] = query.Differ,
            ["q"] = query.Search
        };
        var path = QueryHelpers.AddQueryString($"bicam/2027/departments/{Uri.EscapeDataString(departmentId)}", parameters);
        return GetAsync<BicamDepartmentPage>(path, true, validators, cancellationToken);
    }

    public Task<BicamResponse<List<BicamChange>>> GetChangesAsync(
        BicamChangesQuery? query = null, BicamValidators? validators = null,
        CancellationToken cancellationToken = default)
    {
        query ??= new BicamChangesQuery();
        ValidateLimit(query.Limit, 1000);
        if (query.Since < 0) throw new ArgumentOutOfRangeException(nameof(query), "Since cannot be negative.");
        var parameters = new Dictionary<string, string?>
        {
            ["department"] = query.Department,
            ["since"] = query.Since?.ToString(CultureInfo.InvariantCulture),
            ["limit"] = query.Limit?.ToString(CultureInfo.InvariantCulture),
            ["cursor"] = query.Cursor
        };
        return GetAsync<List<BicamChange>>(QueryHelpers.AddQueryString("bicam/2027/changes", parameters), true, validators, cancellationToken);
    }

    private async Task<BicamResponse<T>> GetAsync<T>(string path, bool paginated, BicamValidators? validators, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (validators?.ETag is not null) request.Headers.IfNoneMatch.Add(EntityTagHeaderValue.Parse(validators.ETag));
            if (validators?.LastModified is not null) request.Headers.IfModifiedSince = validators.LastModified;

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException ex) when (attempt < MaxAttempts)
            {
                logger.LogWarning(ex, "BetterGov request failed on attempt {Attempt}; retrying", attempt);
                await Task.Delay(Backoff(attempt), cancellationToken);
                continue;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested && attempt < MaxAttempts)
            {
                logger.LogWarning(ex, "BetterGov request timed out on attempt {Attempt}; retrying", attempt);
                await Task.Delay(Backoff(attempt), cancellationToken);
                continue;
            }
            catch (HttpRequestException ex)
            {
                logger.LogError(ex, "BetterGov request failed after {Attempt} attempts", attempt);
                throw;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "BetterGov request timed out after {Attempt} attempts", attempt);
                throw;
            }

            using (response)
            {
                var uri = response.RequestMessage?.RequestUri ?? new Uri(client.BaseAddress!, path);
                var etag = response.Headers.ETag?.ToString();
                var lastModified = response.Content.Headers.LastModified;
                var contentType = response.Content.Headers.ContentType?.ToString();
                if (response.StatusCode == HttpStatusCode.NotModified)
                {
                    if (validators?.ETag is null && validators?.LastModified is null)
                        throw new InvalidDataException("BetterGov returned 304 for an unconditional request.");
                    return new BicamResponse<T>(uri, 304, etag, lastModified, contentType, null, null, null);
                }

                if (IsTransient(response.StatusCode) && attempt < MaxAttempts)
                {
                    var delay = RetryDelay(response, attempt);
                    if (delay is not null)
                    {
                        logger.LogWarning("BetterGov returned HTTP {Status} on attempt {Attempt}; retrying", (int)response.StatusCode, attempt);
                        await Task.Delay(delay.Value, cancellationToken);
                        continue;
                    }
                }

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    logger.LogError("BetterGov request failed with HTTP {Status}", (int)response.StatusCode);
                    throw new HttpRequestException($"BetterGov returned HTTP {(int)response.StatusCode}.", null, response.StatusCode);
                }

                var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                try
                {
                    using var document = JsonDocument.Parse(body);
                    if (document.RootElement.ValueKind != JsonValueKind.Object ||
                        (paginated && (!document.RootElement.TryGetProperty("next_cursor", out var cursor) ||
                            cursor.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))))
                        throw new JsonException("Missing or invalid pagination cursor.");
                    var envelope = JsonSerializer.Deserialize<BicamEnvelope<T>>(body, JsonOptions)
                        ?? throw new JsonException("Empty BetterGov response.");
                    if (envelope.Meta is null || envelope.Data is null || envelope.Meta.Dataset != "bicam" ||
                        envelope.Meta.FiscalYear != 2027 || envelope.Meta.Currency != "PHP" || envelope.Meta.Scale != "pesos")
                        throw new JsonException("Unexpected BetterGov Bicam metadata or data.");
                    if (envelope.Data is BicamOverview overview && (overview.Departments is null || string.IsNullOrWhiteSpace(overview.Title)) ||
                        envelope.Data is BicamDepartmentPage page && (page.Rows is null || page.Items is null || string.IsNullOrWhiteSpace(page.Id)))
                        throw new JsonException("Incomplete BetterGov Bicam data.");
                    return new BicamResponse<T>(uri, 200, etag, lastModified, contentType, body, SHA256.HashData(body), envelope);
                }
                catch (JsonException ex)
                {
                    logger.LogError(ex, "Invalid BetterGov Bicam response");
                    throw new BicamInvalidPayloadException(
                        new BicamResponse<object>(uri, 200, etag, lastModified, contentType, body, SHA256.HashData(body), null), ex);
                }
            }
        }
        throw new InvalidOperationException("BetterGov retry loop terminated unexpectedly.");
    }

    private static void ValidateLimit(int? limit, int maximum)
    {
        if (limit is not null && (limit < 1 || limit > maximum))
            throw new ArgumentOutOfRangeException(nameof(limit), $"Limit must be between 1 and {maximum}.");
    }

    private static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

    private static TimeSpan Backoff(int attempt) => TimeSpan.FromMilliseconds(200 * (1 << (attempt - 1)) + Random.Shared.Next(100));

    private static TimeSpan? RetryDelay(HttpResponseMessage response, int attempt)
    {
        var retryAfter = response.Headers.RetryAfter;
        var delay = retryAfter?.Delta ?? (retryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : Backoff(attempt));
        if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;
        return delay <= TimeSpan.FromSeconds(30) ? delay : null;
    }
}
