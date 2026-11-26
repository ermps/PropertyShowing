using Microsoft.AspNetCore.Mvc;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;

namespace PropertyBooking.API.Controllers;

[ApiController]
[Route("bookings")]
[Produces("application/json")]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>
    /// Transitions a booking's status (Confirmed -> Cancelled, Attended, or NoShow).
    /// </summary>
    /// <remarks>
    /// Enforces actor authorization (owner vs renter), timing rules (before or after slot start), and final-state immutability.
    /// </remarks>
    [HttpPost("{id:guid}/transitions")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponse>> TransitionBooking(
        [FromRoute] Guid id,
        [FromBody] TransitionBookingRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _bookingService.TransitionBookingAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Retrieves the complete status transition history for a booking.
    /// </summary>
    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BookingHistoryResponse>>> GetBookingHistory(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var history = await _bookingService.GetBookingHistoryAsync(id, cancellationToken);
        return Ok(history);
    }
}
