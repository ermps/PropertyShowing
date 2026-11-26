using Microsoft.EntityFrameworkCore;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Domain.Entities;
using PropertyBooking.Infrastructure.Persistence;

namespace PropertyBooking.Infrastructure.Repositories;

public sealed class ShowingSlotRepository : IShowingSlotRepository
{
    private readonly PropertyBookingDbContext _context;

    public ShowingSlotRepository(PropertyBookingDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ShowingSlot slot, CancellationToken cancellationToken = default)
    {
        await _context.ShowingSlots.AddAsync(slot, cancellationToken);
    }

    public async Task<ShowingSlot?> GetByIdWithBookingsForUpdateAsync(
        Guid slotId,
        CancellationToken cancellationToken = default)
    {
        // Acquire a row-level update lock (UPDLOCK, ROWLOCK) on the parent ShowingSlot row
        // inside the active transaction to serialize concurrent bookings for the same slot.
        var slot = await _context.ShowingSlots
            .FromSqlInterpolated($"SELECT * FROM ShowingSlots WITH (UPDLOCK, ROWLOCK) WHERE Id = {slotId}")
            .FirstOrDefaultAsync(cancellationToken);

        if (slot is null)
        {
            return null;
        }

        await _context.Entry(slot)
            .Collection(s => s.Bookings)
            .LoadAsync(cancellationToken);

        return slot;
    }

    public async Task<(IReadOnlyList<ShowingSlot> Items, int TotalCount)> GetFilteredAsync(
        Guid? propertyId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ShowingSlots
            .AsNoTracking()
            .Include(s => s.Bookings)
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(s => s.PropertyId == propertyId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(s => s.StartsAt >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(s => s.StartsAt <= to.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(s => s.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
