using PropertyBooking.Domain.Enums;

namespace PropertyBooking.Domain.Entities;

/// <summary>
/// Immutable audit log entry recording a booking's status transition.
/// </summary>
public class BookingHistory
{
    private BookingHistory() { }

    internal BookingHistory(
        Guid bookingId,
        BookingStatus? previousStatus,
        BookingStatus newStatus,
        BookingActor actor,
        string? reason,
        DateTimeOffset changedAt)
    {
        Id = Guid.NewGuid();
        BookingId = bookingId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        Actor = actor;
        Reason = reason;
        ChangedAt = changedAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid BookingId { get; private set; }
    public Booking? Booking { get; private set; }
    public BookingStatus? PreviousStatus { get; private set; }
    public BookingStatus NewStatus { get; private set; }
    public BookingActor Actor { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }
}
