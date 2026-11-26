using PropertyBooking.Domain.Entities;
using PropertyBooking.Domain.Enums;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.UnitTests.Domain;

public class ShowingSlotTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_WithValidParameters_CreatesSlotWithFullCapacity()
    {
        var propertyId = Guid.NewGuid();
        var startsAt = Now.AddHours(2);

        var slot = new ShowingSlot(propertyId, startsAt, durationMinutes: 45, capacity: 5, Now);

        Assert.NotEqual(Guid.Empty, slot.Id);
        Assert.Equal(propertyId, slot.PropertyId);
        Assert.Equal(startsAt, slot.StartsAt);
        Assert.Equal(45, slot.DurationMinutes);
        Assert.Equal(5, slot.Capacity);
        Assert.Equal(5, slot.GetRemainingSeats());
    }

    [Fact]
    public void Constructor_WithEmptyPropertyId_ThrowsDomainValidationException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new ShowingSlot(Guid.Empty, Now.AddHours(1), 30, 5, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Constructor_WithPastOrCurrentStartsAt_ThrowsDomainValidationException(int minutesOffset)
    {
        Assert.Throws<DomainValidationException>(() =>
            new ShowingSlot(Guid.NewGuid(), Now.AddMinutes(minutesOffset), 30, 5, Now));
    }

    [Theory]
    [InlineData(14)]
    [InlineData(121)]
    public void Constructor_WithInvalidDuration_ThrowsDomainValidationException(int durationMinutes)
    {
        Assert.Throws<DomainValidationException>(() =>
            new ShowingSlot(Guid.NewGuid(), Now.AddHours(1), durationMinutes, 5, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Constructor_WithInvalidCapacity_ThrowsDomainValidationException(int capacity)
    {
        Assert.Throws<DomainValidationException>(() =>
            new ShowingSlot(Guid.NewGuid(), Now.AddHours(1), 30, capacity, Now));
    }

    [Fact]
    public void AddBooking_WithValidRequest_CreatesConfirmedBookingAndReducesRemainingSeats()
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 5, Now);

        var booking = slot.AddBooking("Renter@Example.com", 2, Now);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal("renter@example.com", booking.RenterEmail);
        Assert.Equal(2, booking.PartySize);
        Assert.Equal(3, slot.GetRemainingSeats());
        Assert.Single(booking.History);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void AddBooking_WithInvalidPartySize_ThrowsDomainValidationException(int partySize)
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 10, Now);

        Assert.Throws<DomainValidationException>(() =>
            slot.AddBooking("renter@example.com", partySize, Now));
    }

    [Fact]
    public void AddBooking_ExceedingRemainingSeats_ThrowsDomainConflictException()
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 4, Now);
        slot.AddBooking("first@example.com", 3, Now);

        Assert.Throws<DomainConflictException>(() =>
            slot.AddBooking("second@example.com", 2, Now));
    }

    [Fact]
    public void AddBooking_DuplicateActiveBookingForSameRenter_ThrowsDomainConflictException()
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 10, Now);
        slot.AddBooking("renter@example.com", 2, Now);

        Assert.Throws<DomainConflictException>(() =>
            slot.AddBooking("RENTER@example.com", 1, Now));
    }

    [Fact]
    public void AddBooking_AfterCancellation_ReleasesSeatsAndAllowsRebooking()
    {
        var slotStart = Now.AddHours(2);
        var slot = new ShowingSlot(Guid.NewGuid(), slotStart, 30, 4, Now);
        var firstBooking = slot.AddBooking("renter@example.com", 4, Now);

        Assert.Equal(0, slot.GetRemainingSeats());

        firstBooking.TransitionTo(BookingStatus.Cancelled, BookingActor.Renter, "Plans changed", slotStart, Now.AddMinutes(10));

        Assert.Equal(4, slot.GetRemainingSeats());

        var secondBooking = slot.AddBooking("renter@example.com", 2, Now.AddMinutes(15));
        Assert.Equal(BookingStatus.Confirmed, secondBooking.Status);
        Assert.Equal(2, slot.GetRemainingSeats());
    }
}
