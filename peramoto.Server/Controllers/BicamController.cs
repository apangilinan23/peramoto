using Microsoft.AspNetCore.Mvc;
using peramoto.Server.Domain.Bicam;

namespace peramoto.Server.Controllers;

[ApiController]
[Route("api/v1/bicam/2027")]
public sealed class BicamController(
    IBicamSnapshotService snapshots,
    IBicamProjectService projects,
    IBicamMapService map,
    IBicamGazetteerService gazetteer) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken) =>
        ToActionResult(await snapshots.GetOverviewAsync(cancellationToken));

    [HttpGet("projects")]
    public async Task<IActionResult> GetProjects([FromQuery] long? afterId, [FromQuery] long? batchId, [FromQuery] int limit = 25,
        [FromQuery] string? q = null, CancellationToken cancellationToken = default) =>
        ToActionResult(await projects.GetProjectsAsync(afterId, batchId, limit, q, cancellationToken));

    [HttpGet("projects/{id:long}")]
    public async Task<IActionResult> GetProject(long id, CancellationToken cancellationToken) =>
        ToActionResult(await projects.GetProjectAsync(id, cancellationToken));

    [HttpGet("map/projects")]
    public async Task<IActionResult> GetMapProjects([FromQuery] BicamMapQuery parameters, CancellationToken cancellationToken) =>
        ToActionResult(await map.GetProjectsAsync(parameters, cancellationToken));

    [HttpGet("map/filters")]
    public async Task<IActionResult> GetMapFilters(CancellationToken cancellationToken) =>
        ToActionResult(await map.GetFiltersAsync(cancellationToken));

    [HttpGet("map/place-names")]
    public IActionResult GetPlaceNames([FromQuery] string? q, [FromQuery] int limit = 10) =>
        ToActionResult(gazetteer.GetPlaceNames(q, limit));

    [HttpGet("map/gazetteer")]
    public async Task<IActionResult> GetGazetteerSuggestions([FromQuery] long? afterId, [FromQuery] long? batchId, [FromQuery] int limit = 30,
        [FromQuery] string? q = null, CancellationToken cancellationToken = default) =>
        ToActionResult(await gazetteer.GetSuggestionsAsync(afterId, batchId, limit, q, cancellationToken));

    [HttpGet("map/candidates")]
    public async Task<IActionResult> GetMapCandidates([FromQuery] BicamMapCandidateQuery parameters, CancellationToken cancellationToken) =>
        ToActionResult(await map.GetCandidatesAsync(parameters, cancellationToken));

    private IActionResult ToActionResult<T>(BicamResult<T> result) => result.Kind switch
    {
        BicamResultKind.Success => Ok(result.Value),
        BicamResultKind.Invalid when result.Error is null => BadRequest(),
        BicamResultKind.Invalid => BadRequest(new ProblemDetails { Title = result.Error, Status = 400 }),
        BicamResultKind.Pending => Accepted(result.Snapshot),
        BicamResultKind.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, result.Snapshot),
        BicamResultKind.Conflict => Conflict(new ProblemDetails { Title = result.Error, Status = 409 }),
        BicamResultKind.NotFound => NotFound(),
        _ => throw new InvalidOperationException("Unknown Bicam service result.")
    };
}
