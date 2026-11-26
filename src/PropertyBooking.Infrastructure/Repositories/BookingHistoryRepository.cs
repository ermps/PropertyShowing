using Microsoft.EntityFrameworkCore;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Domain.Entities;
using PropertyBooking.Infrastructure.Persistence;

namespace PropertyBooking.Infrastructure.Repositories;

public sealed class BookingHistoryRepository : IBookingHistoryRepository
{
    private readonly PropertyBookingDbContext _context;

    public BookingHistoryRepository(PropertyBookingDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(BookingHistory history, CancellationToken cancellationToken = default)
    {
        await _context.BookingHistories.AddAsync(history, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingHistory>> GetByBookingIdAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        return await _context.BookingHistories
            .AsNoTracking()
            .Where(h => h.BookingId == bookingId)
            .OrderBy(h => h.ChangedAt)
            .ToListAsync(cancellationToken);
    }
}
