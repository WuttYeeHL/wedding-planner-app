using Microsoft.AspNetCore.Mvc;
using WeddingPlanner.Api.Auth;
using WeddingPlanner.Api.Common;
using WeddingPlanner.Application.Weddings;

namespace WeddingPlanner.Api.Controllers;

/// <summary>
/// The signed-in user's weddings. No [Authorize] needed: the fallback policy requires a signed-in user.
/// Membership is checked in <see cref="WeddingService"/>, not here, so the controller stays thin.
/// </summary>
[ApiController]
[Route("api/weddings")]
public sealed class WeddingsController(WeddingService weddingService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<WeddingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<WeddingResponse>> Create(
        CreateWeddingRequest request, CancellationToken cancellationToken)
    {
        var result = await weddingService.CreateAsync(User.GetUserId(), request, cancellationToken);

        // 201 with a Location header pointing at GET /api/weddings/{id}.
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : this.ToProblem(result.Error);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WeddingSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<WeddingSummaryResponse>>> ListMine(CancellationToken cancellationToken)
    {
        var weddings = await weddingService.ListMineAsync(User.GetUserId(), cancellationToken);

        return Ok(weddings);
    }

    // ":guid" makes a non-GUID id (e.g. /api/weddings/abc) a 404 before the action runs.
    [HttpGet("{id:guid}")]
    [ProducesResponseType<WeddingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WeddingResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await weddingService.GetByIdAsync(id, User.GetUserId(), cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : this.ToProblem(result.Error);
    }
}
