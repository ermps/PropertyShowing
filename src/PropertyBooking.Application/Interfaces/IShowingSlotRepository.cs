using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Application.Interfaces;

public interface IShowingSlotRepository
{
    Task AddAsync(ShowingSlot slot, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a slot and its bookings while acquiring a database row-level update lock
    /// to prevent concurrent overbooking.
    /// </summary>
    Task<ShowingSlot?> GetByIdWithBookingsForUpdateAsync(Guid slotId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ShowingSlot> Items, int TotalCount)> GetFilteredAsync(
        Guid? propertyId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
