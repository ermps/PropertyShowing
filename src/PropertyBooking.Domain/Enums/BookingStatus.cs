namespace PropertyBooking.Domain.Enums;

/// <summary>
/// Represents the lifecycle status of a property showing booking.
/// </summary>
public enum BookingStatus
{
    Confirmed = 1,
    Cancelled = 2,
    Attended = 3,
    NoShow = 4
}
