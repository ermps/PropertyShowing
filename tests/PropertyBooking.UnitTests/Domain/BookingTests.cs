using PropertyBooking.Domain.Entities;
using PropertyBooking.Domain.Enums;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.UnitTests.Domain;

public class BookingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static (ShowingSlot Slot, Booking Booking) CreateConfirmedBooking()
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 5, Now);
        var booking = slot.AddBooking("renter@example.com", 2, Now);
        return (slot, booking);
    }

    [Theory]
    [InlineData(BookingActor.Renter)]
    [InlineData(BookingActor.Owner)]
    public void TransitionTo_CancelledBeforeSlotStarts_AllowedForOwnerAndRenter(BookingActor actor)
    {
        var (slot, booking) = CreateConfirmedBooking();

        var history = booking.TransitionTo(
            BookingStatus.Cancelled,
            actor,
            "Cancelled before start",
            slot.StartsAt,
            Now.AddHours(1));

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(BookingStatus.Confirmed, history.PreviousStatus);
        Assert.Equal(BookingStatus.Cancelled, history.NewStatus);
        Assert.Equal(actor, history.Actor);
        Assert.Equal(2, booking.History.Count);
    }

    [Fact]
    public void TransitionTo_CancelledAfterSlotStarts_ThrowsDomainConflictException()
    {
        var (slot, booking) = CreateConfirmedBooking();

        Assert.Throws<DomainConflictException>(() =>
            booking.TransitionTo(
                BookingStatus.Cancelled,
                BookingActor.Renter,
                "Too late",
                slot.StartsAt,
                slot.StartsAt.AddMinutes(1)));
    }

    [Theory]
    [InlineData(BookingStatus.Attended)]
    [InlineData(BookingStatus.NoShow)]
    public void TransitionTo_AttendedOrNoShowByOwnerAfterStart_Succeeds(BookingStatus targetStatus)
    {
        var (slot, booking) = CreateConfirmedBooking();

        var history = booking.TransitionTo(
            targetStatus,
            BookingActor.Owner,
            "Marked by owner",
            slot.StartsAt,
            slot.StartsAt.AddMinutes(15));

        Assert.Equal(targetStatus, booking.Status);
        Assert.Equal(targetStatus, history.NewStatus);
        Assert.Equal(BookingActor.Owner, history.Actor);
    }

    [Theory]
    [InlineData(BookingStatus.Attended)]
    [InlineData(BookingStatus.NoShow)]
    public void TransitionTo_AttendedOrNoShowByRenter_ThrowsDomainConflictException(BookingStatus targetStatus)
    {
        var (slot, booking) = CreateConfirmedBooking();

        Assert.Throws<DomainConflictException>(() =>
            booking.TransitionTo(
                targetStatus,
                BookingActor.Renter,
                "Not allowed",
                slot.StartsAt,
                slot.StartsAt.AddMinutes(15)));
    }

    [Theory]
    [InlineData(BookingStatus.Attended)]
    [InlineData(BookingStatus.NoShow)]
    public void TransitionTo_AttendedOrNoShowBeforeSlotStarts_ThrowsDomainConflictException(BookingStatus targetStatus)
    {
        var (slot, booking) = CreateConfirmedBooking();

        Assert.Throws<DomainConflictException>(() =>
            booking.TransitionTo(
                targetStatus,
                BookingActor.Owner,
                "Too early",
                slot.StartsAt,
                slot.StartsAt.AddMinutes(-5)));
    }

    [Theory]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Attended)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.NoShow)]
    [InlineData(BookingStatus.Attended, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Attended, BookingStatus.NoShow)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Attended)]
    public void TransitionTo_FromFinalState_ThrowsDomainConflictException(
        BookingStatus finalState,
        BookingStatus nextAttempt)
    {
        var (slot, booking) = CreateConfirmedBooking();
        var transitionTime = finalState == BookingStatus.Cancelled
            ? slot.StartsAt.AddMinutes(-10)
            : slot.StartsAt.AddMinutes(10);

        booking.TransitionTo(finalState, BookingActor.Owner, "Initial transition", slot.StartsAt, transitionTime);

        Assert.Throws<DomainConflictException>(() =>
            booking.TransitionTo(nextAttempt, BookingActor.Owner, "Invalid second transition", slot.StartsAt, transitionTime.AddMinutes(1)));
    }
}
