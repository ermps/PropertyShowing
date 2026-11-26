using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Application.Interfaces;

public interface IBookingHistoryRepository
{
    Task AddAsync(BookingHistory history, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingHistory>> GetByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken = default);
}
