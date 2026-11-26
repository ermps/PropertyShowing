using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Application.Interfaces;

public interface IBookingRepository
{
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
    Task<Booking?> GetByIdWithSlotAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid bookingId, CancellationToken cancellationToken = default);
}
