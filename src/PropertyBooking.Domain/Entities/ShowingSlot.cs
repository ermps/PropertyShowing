using PropertyBooking.Domain.Enums;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.Domain.Entities;

/// <summary>
/// Represents a scheduled property showing time slot with a fixed seat capacity.
/// </summary>
public class ShowingSlot
{
    public const int MinDurationMinutes = 15;
    public const int MaxDurationMinutes = 120;
    public const int MinCapacity = 1;
    public const int MaxCapacity = 20;

    private readonly List<Booking> _bookings = new();

    private ShowingSlot() { }

    public ShowingSlot(
        Guid propertyId,
        DateTimeOffset startsAt,
        int durationMinutes,
        int capacity,
        DateTimeOffset utcNow)
    {
        if (propertyId == Guid.Empty)
        {
            throw new DomainValidationException("PropertyId must be a non-empty GUID.");
        }

        if (startsAt <= utcNow)
        {
            throw new DomainValidationException("StartsAt must be in the future.");
        }

        if (durationMinutes is < MinDurationMinutes or > MaxDurationMinutes)
        {
            throw new DomainValidationException(
                $"DurationMinutes must be between {MinDurationMinutes} and {MaxDurationMinutes}.");
        }

        if (capacity is < MinCapacity or > MaxCapacity)
        {
            throw new DomainValidationException(
                $"Capacity must be between {MinCapacity} and {MaxCapacity}.");
        }

        Id = Guid.NewGuid();
        PropertyId = propertyId;
        StartsAt = startsAt.ToUniversalTime();
        DurationMinutes = durationMinutes;
        Capacity = capacity;
        CreatedAt = utcNow.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid PropertyId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public int DurationMinutes { get; private set; }
    public int Capacity { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();

    /// <summary>
    /// Calculates remaining available seats by subtracting all non-cancelled bookings from capacity.
    /// </summary>
    public int GetRemainingSeats()
    {
        var reservedSeats = _bookings
            .Where(b => b.Status != BookingStatus.Cancelled)
            .Sum(b => b.PartySize);

        return Math.Max(0, Capacity - reservedSeats);
    }

    /// <summary>
    /// Validates business rules and creates a new confirmed booking for this slot.
    /// </summary>
    public Booking AddBooking(string renterEmail, int partySize, DateTimeOffset utcNow)
    {
        if (StartsAt <= utcNow)
        {
            throw new DomainConflictException("Cannot book a showing slot that has already started.");
        }

        if (partySize is < Booking.MinPartySize or > Booking.MaxPartySize)
        {
            throw new DomainValidationException(
                $"PartySize must be between {Booking.MinPartySize} and {Booking.MaxPartySize}.");
        }

        var normalizedEmail = NormalizeEmail(renterEmail);

        var hasActiveBooking = _bookings.Any(b =>
            b.Status == BookingStatus.Confirmed &&
            string.Equals(b.RenterEmail, normalizedEmail, StringComparison.OrdinalIgnoreCase));

        if (hasActiveBooking)
        {
            throw new DomainConflictException(
                $"Renter '{normalizedEmail}' already has an active booking for this slot.");
        }

        var remainingSeats = GetRemainingSeats();
        if (partySize > remainingSeats)
        {
            throw new DomainConflictException(
                $"Insufficient seats available. Requested {partySize}, but only {remainingSeats} remaining.");
        }

        var booking = new Booking(Id, normalizedEmail, partySize, utcNow);
        _bookings.Add(booking);
        return booking;
    }

    private static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainValidationException("RenterEmail is required.");
        }

        return email.Trim().ToLowerInvariant();
    }
}
