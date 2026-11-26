using PropertyBooking.Domain.Enums;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.Domain.Entities;

/// <summary>
/// Represents a renter's reservation for a property showing slot.
/// </summary>
public class Booking
{
    public const int MinPartySize = 1;
    public const int MaxPartySize = 6;

    private readonly List<BookingHistory> _history = new();

    private Booking() { }

    internal Booking(Guid showingSlotId, string normalizedRenterEmail, int partySize, DateTimeOffset utcNow)
    {
        if (showingSlotId == Guid.Empty)
        {
            throw new DomainValidationException("ShowingSlotId must be a non-empty GUID.");
        }

        if (string.IsNullOrWhiteSpace(normalizedRenterEmail))
        {
            throw new DomainValidationException("RenterEmail is required.");
        }

        if (partySize is < MinPartySize or > MaxPartySize)
        {
            throw new DomainValidationException(
                $"PartySize must be between {MinPartySize} and {MaxPartySize}.");
        }

        var timestamp = utcNow.ToUniversalTime();
        Id = Guid.NewGuid();
        ShowingSlotId = showingSlotId;
        RenterEmail = normalizedRenterEmail;
        PartySize = partySize;
        Status = BookingStatus.Confirmed;
        CreatedAt = timestamp;
        UpdatedAt = timestamp;

        _history.Add(new BookingHistory(
            Id,
            previousStatus: null,
            newStatus: BookingStatus.Confirmed,
            actor: BookingActor.Renter,
            reason: "Booking created",
            changedAt: timestamp));
    }

    public Guid Id { get; private set; }
    public Guid ShowingSlotId { get; private set; }
    public ShowingSlot? ShowingSlot { get; private set; }
    public string RenterEmail { get; private set; } = string.Empty;
    public int PartySize { get; private set; }
    public BookingStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<BookingHistory> History => _history.AsReadOnly();

    /// <summary>
    /// Transitions the booking to a new status while enforcing actor, timing, and state machine rules.
    /// </summary>
    public BookingHistory TransitionTo(
        BookingStatus targetStatus,
        BookingActor actor,
        string? reason,
        DateTimeOffset slotStartsAt,
        DateTimeOffset utcNow)
    {
        if (Status is BookingStatus.Cancelled or BookingStatus.Attended or BookingStatus.NoShow)
        {
            throw new DomainConflictException(
                $"Booking is in final state '{Status}' and cannot transition to '{targetStatus}'.");
        }

        if (Status != BookingStatus.Confirmed)
        {
            throw new DomainConflictException(
                $"Invalid booking transition from '{Status}' to '{targetStatus}'.");
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var normalizedSlotStart = slotStartsAt.ToUniversalTime();

        switch (targetStatus)
        {
            case BookingStatus.Cancelled:
                if (normalizedNow >= normalizedSlotStart)
                {
                    throw new DomainConflictException(
                        "Bookings can only be cancelled before the showing slot starts.");
                }
                break;

            case BookingStatus.Attended:
            case BookingStatus.NoShow:
                if (actor != BookingActor.Owner)
                {
                    throw new DomainConflictException(
                        $"Only an owner can mark a booking as '{targetStatus}'.");
                }

                if (normalizedNow < normalizedSlotStart)
                {
                    throw new DomainConflictException(
                        $"Bookings can only be marked as '{targetStatus}' after the showing slot starts.");
                }
                break;

            default:
                throw new DomainConflictException(
                    $"Invalid booking transition from '{Status}' to '{targetStatus}'.");
        }

        var previousStatus = Status;
        Status = targetStatus;
        UpdatedAt = normalizedNow;

        var historyEntry = new BookingHistory(
            Id,
            previousStatus,
            targetStatus,
            actor,
            string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            normalizedNow);

        _history.Add(historyEntry);
        return historyEntry;
    }
}
