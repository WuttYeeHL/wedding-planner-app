using Microsoft.AspNetCore.Mvc;
using WeddingPlanner.Api.Auth;
using WeddingPlanner.Api.Common;
using WeddingPlanner.Application.Events;

namespace WeddingPlanner.Api.Controllers;

/// <summary>
/// A wedding's events, nested under the wedding because an event always belongs to exactly one.
/// No [Authorize] needed: the fallback policy requires a signed-in user.
/// Membership is checked in <see cref="EventService"/>, not here, so the controller stays thin.
/// </summary>
[ApiController]
[Route("api/weddings/{weddingId:guid}/events")]
public sealed class EventsController(EventService eventService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<EventResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> Create(
        Guid weddingId, CreateEventRequest request, CancellationToken cancellationToken)
    {
        var result = await eventService.CreateAsync(weddingId, User.GetUserId(), request, cancellationToken);

        // 201 with a Location header pointing at GET /api/weddings/{weddingId}/events/{id}.
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { weddingId, id = result.Value.Id }, result.Value)
            : this.ToProblem(result.Error);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EventResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> List(
        Guid weddingId, CancellationToken cancellationToken)
    {
        var result = await eventService.ListAsync(weddingId, User.GetUserId(), cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : this.ToProblem(result.Error);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> GetById(
        Guid weddingId, Guid id, CancellationToken cancellationToken)
    {
        var result = await eventService.GetByIdAsync(weddingId, id, User.GetUserId(), cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : this.ToProblem(result.Error);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<EventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponse>> Update(
        Guid weddingId, Guid id, UpdateEventRequest request, CancellationToken cancellationToken)
    {
        var result = await eventService.UpdateAsync(weddingId, id, User.GetUserId(), request, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : this.ToProblem(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid weddingId, Guid id, CancellationToken cancellationToken)
    {
        var result = await eventService.DeleteAsync(weddingId, id, User.GetUserId(), cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : this.ToProblem(result.Error);
    }
}
