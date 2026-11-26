using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Application.Services;
using PropertyBooking.Application.Validators;
using PropertyBooking.Domain.Entities;
using PropertyBooking.Domain.Enums;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.UnitTests.Application;

public class BookingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly IShowingSlotRepository _slotRepository = Substitute.For<IShowingSlotRepository>();
    private readonly IBookingRepository _bookingRepository = Substitute.For<IBookingRepository>();
    private readonly IBookingHistoryRepository _historyRepository = Substitute.For<IBookingHistoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _unitOfWork.ExecuteInTransactionAsync(
                Arg.Any<Func<CancellationToken, Task<BookingResponse>>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var fn = callInfo.Arg<Func<CancellationToken, Task<BookingResponse>>>();
                var ct = callInfo.Arg<CancellationToken>();
                return fn(ct);
            });

        _service = new BookingService(
            _slotRepository,
            _bookingRepository,
            _historyRepository,
            _unitOfWork,
            _dateTimeProvider,
            new CreateBookingRequestValidator(),
            new TransitionBookingRequestValidator(),
            NullLogger<BookingService>.Instance);
    }

    [Fact]
    public async Task CreateBookingAsync_SlotNotFound_ThrowsEntityNotFoundException()
    {
        var slotId = Guid.NewGuid();
        _slotRepository.GetByIdWithBookingsForUpdateAsync(slotId, Arg.Any<CancellationToken>())
            .Returns((ShowingSlot?)null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            _service.CreateBookingAsync(slotId, new CreateBookingRequest("renter@example.com", 2)));
    }

    [Fact]
    public async Task CreateBookingAsync_InvalidEmail_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.CreateBookingAsync(Guid.NewGuid(), new CreateBookingRequest("not-an-email", 2)));
    }

    [Fact]
    public async Task TransitionBookingAsync_ValidCancellation_AddsHistoryAndSaves()
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 5, Now);
        var booking = slot.AddBooking("renter@example.com", 2, Now);
        typeof(Booking).GetProperty(nameof(Booking.ShowingSlot))!.SetValue(booking, slot);

        _bookingRepository.GetByIdWithSlotAsync(booking.Id, Arg.Any<CancellationToken>())
            .Returns(booking);

        var result = await _service.TransitionBookingAsync(
            booking.Id,
            new TransitionBookingRequest(BookingStatus.Cancelled, BookingActor.Renter, "Changed mind"));

        Assert.Equal(BookingStatus.Cancelled, result.Status);
        await _historyRepository.Received(1).AddAsync(Arg.Any<BookingHistory>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetBookingHistoryAsync_BookingNotFound_ThrowsEntityNotFoundException()
    {
        var bookingId = Guid.NewGuid();
        _bookingRepository.ExistsAsync(bookingId, Arg.Any<CancellationToken>()).Returns(false);

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            _service.GetBookingHistoryAsync(bookingId));
    }
}
