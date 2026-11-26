namespace PropertyBooking.Domain.Enums;

/// <summary>
/// Represents the actor initiating a booking action or status transition.
/// </summary>
public enum BookingActor
{
    Owner = 1,
    Renter = 2
}
