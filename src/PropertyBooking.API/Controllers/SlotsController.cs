using Microsoft.AspNetCore.Mvc;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;

namespace PropertyBooking.API.Controllers;

[ApiController]
[Route("slots")]
[Produces("application/json")]
public sealed class SlotsController : ControllerBase
{
    private readonly IShowingSlotService _slotService;
    private readonly IBookingService _bookingService;

    public SlotsController(
        IShowingSlotService slotService,
        IBookingService bookingService)
    {
        _slotService = slotService;
        _bookingService = bookingService;
    }

    /// <summary>
    /// Creates a new property showing slot.
    /// </summary>
    /// <remarks>
    /// Creates a future showing slot for a property with duration between 15 and 120 minutes and capacity between 1 and 20 seats.
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(typeof(ShowingSlotResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ShowingSlotResponse>> CreateSlot(
        [FromBody] CreateSlotRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _slotService.CreateSlotAsync(request, cancellationToken);
        return Created($"/slots/{created.Id}", created);
    }

    /// <summary>
    /// Retrieves filtered and paginated property showing slots sorted by start time ascending.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ShowingSlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ShowingSlotResponse>>> GetSlots(
        [FromQuery] Guid? propertyId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetSlotsQuery(propertyId, from, to, page, pageSize);
        var result = await _slotService.GetSlotsAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Books seats in an available showing slot for a renter.
    /// </summary>
    /// <remarks>
    /// Reserves 1 to 6 seats in the specified slot. Prevents duplicate active bookings by the same renter and prevents overbooking under concurrency.
    /// </remarks>
    [HttpPost("{id:guid}/bookings")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingResponse>> CreateBooking(
        [FromRoute] Guid id,
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _bookingService.CreateBookingAsync(id, request, cancellationToken);
        return Created($"/bookings/{created.Id}", created);
    }
}
