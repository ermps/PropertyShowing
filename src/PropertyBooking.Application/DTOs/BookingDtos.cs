using PropertyBooking.Domain.Enums;

namespace PropertyBooking.Application.DTOs;

public sealed record CreateBookingRequest(
    string RenterEmail,
    int PartySize);

public sealed record BookingResponse(
    Guid Id,
    Guid ShowingSlotId,
    string RenterEmail,
    int PartySize,
    BookingStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record TransitionBookingRequest(
    BookingStatus TargetStatus,
    BookingActor Actor,
    string? Reason = null);

public sealed record BookingHistoryResponse(
    Guid Id,
    Guid BookingId,
    BookingStatus? PreviousStatus,
    BookingStatus NewStatus,
    BookingActor Actor,
    string? Reason,
    DateTimeOffset ChangedAt);
