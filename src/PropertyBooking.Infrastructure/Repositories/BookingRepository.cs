using Microsoft.EntityFrameworkCore;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Domain.Entities;
using PropertyBooking.Infrastructure.Persistence;

namespace PropertyBooking.Infrastructure.Repositories;

public sealed class BookingRepository : IBookingRepository
{
    private readonly PropertyBookingDbContext _context;

    public BookingRepository(PropertyBookingDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        await _context.Bookings.AddAsync(booking, cancellationToken);
    }

    public async Task<Booking?> GetByIdWithSlotAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .Include(b => b.ShowingSlot)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .AsNoTracking()
            .AnyAsync(b => b.Id == bookingId, cancellationToken);
    }
}
