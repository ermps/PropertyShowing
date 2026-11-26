using FluentValidation;
using Microsoft.Extensions.Logging;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Domain.Entities;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.Application.Services;

public sealed class BookingService : IBookingService
{
    private readonly IShowingSlotRepository _slotRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly IBookingHistoryRepository _historyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IValidator<CreateBookingRequest> _createValidator;
    private readonly IValidator<TransitionBookingRequest> _transitionValidator;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        IShowingSlotRepository slotRepository,
        IBookingRepository bookingRepository,
        IBookingHistoryRepository historyRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IValidator<CreateBookingRequest> createValidator,
        IValidator<TransitionBookingRequest> transitionValidator,
        ILogger<BookingService> logger)
    {
        _slotRepository = slotRepository;
        _bookingRepository = bookingRepository;
        _historyRepository = historyRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _createValidator = createValidator;
        _transitionValidator = transitionValidator;
        _logger = logger;
    }

    public async Task<BookingResponse> CreateBookingAsync(
        Guid slotId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var slot = await _slotRepository.GetByIdWithBookingsForUpdateAsync(slotId, ct)
                ?? throw new EntityNotFoundException(nameof(ShowingSlot), slotId);

            var booking = slot.AddBooking(request.RenterEmail, request.PartySize, _dateTimeProvider.UtcNow);

            await _bookingRepository.AddAsync(booking, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Created booking {BookingId} for slot {SlotId}, renter {RenterEmail}, partySize {PartySize}",
                booking.Id, slotId, booking.RenterEmail, booking.PartySize);

            return MapToResponse(booking);
        }, cancellationToken);
    }

    public async Task<BookingResponse> TransitionBookingAsync(
        Guid bookingId,
        TransitionBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        await _transitionValidator.ValidateAndThrowAsync(request, cancellationToken);

        var booking = await _bookingRepository.GetByIdWithSlotAsync(bookingId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Booking), bookingId);

        var slotStartsAt = booking.ShowingSlot?.StartsAt
            ?? throw new InvalidOperationException($"ShowingSlot for booking '{bookingId}' was not loaded.");

        var previousStatus = booking.Status;
        var historyEntry = booking.TransitionTo(
            request.TargetStatus,
            request.Actor,
            request.Reason,
            slotStartsAt,
            _dateTimeProvider.UtcNow);

        await _historyRepository.AddAsync(historyEntry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Transitioned booking {BookingId} from {PreviousStatus} to {NewStatus} by {Actor}",
            booking.Id, previousStatus, booking.Status, request.Actor);

        return MapToResponse(booking);
    }

    public async Task<IReadOnlyList<BookingHistoryResponse>> GetBookingHistoryAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _bookingRepository.ExistsAsync(bookingId, cancellationToken);
        if (!exists)
        {
            throw new EntityNotFoundException(nameof(Booking), bookingId);
        }

        var history = await _historyRepository.GetByBookingIdAsync(bookingId, cancellationToken);

        return history
            .OrderBy(h => h.ChangedAt)
            .Select(h => new BookingHistoryResponse(
                h.Id,
                h.BookingId,
                h.PreviousStatus,
                h.NewStatus,
                h.Actor,
                h.Reason,
                h.ChangedAt))
            .ToList();
    }

    private static BookingResponse MapToResponse(Booking booking) => new(
        booking.Id,
        booking.ShowingSlotId,
        booking.RenterEmail,
        booking.PartySize,
        booking.Status,
        booking.CreatedAt,
        booking.UpdatedAt);
}
