using PropertyBooking.Application.DTOs;

namespace PropertyBooking.Application.Interfaces;

public interface IBookingService
{
    Task<BookingResponse> CreateBookingAsync(
        Guid slotId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<BookingResponse> TransitionBookingAsync(
        Guid bookingId,
        TransitionBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingHistoryResponse>> GetBookingHistoryAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default);
}
