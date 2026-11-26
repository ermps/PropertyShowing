using FluentValidation;
using Microsoft.Extensions.Logging;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Application.Services;

public sealed class ShowingSlotService : IShowingSlotService
{
    private readonly IShowingSlotRepository _slotRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IValidator<CreateSlotRequest> _createValidator;
    private readonly IValidator<GetSlotsQuery> _queryValidator;
    private readonly ILogger<ShowingSlotService> _logger;

    public ShowingSlotService(
        IShowingSlotRepository slotRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IValidator<CreateSlotRequest> createValidator,
        IValidator<GetSlotsQuery> queryValidator,
        ILogger<ShowingSlotService> logger)
    {
        _slotRepository = slotRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _createValidator = createValidator;
        _queryValidator = queryValidator;
        _logger = logger;
    }

    public async Task<ShowingSlotResponse> CreateSlotAsync(
        CreateSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var slot = new ShowingSlot(
            request.PropertyId,
            request.StartsAt,
            request.DurationMinutes,
            request.Capacity,
            _dateTimeProvider.UtcNow);

        await _slotRepository.AddAsync(slot, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Created showing slot {SlotId} for property {PropertyId} starting at {StartsAt} with capacity {Capacity}",
            slot.Id, slot.PropertyId, slot.StartsAt, slot.Capacity);

        return MapToResponse(slot);
    }

    public async Task<PagedResponse<ShowingSlotResponse>> GetSlotsAsync(
        GetSlotsQuery query,
        CancellationToken cancellationToken = default)
    {
        await _queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var (items, totalCount) = await _slotRepository.GetFilteredAsync(
            query.PropertyId,
            query.From,
            query.To,
            query.Page,
            query.PageSize,
            cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);

        var mapped = items.Select(MapToResponse).ToList();

        return new PagedResponse<ShowingSlotResponse>(
            mapped,
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    private static ShowingSlotResponse MapToResponse(ShowingSlot slot) => new(
        slot.Id,
        slot.PropertyId,
        slot.StartsAt,
        slot.DurationMinutes,
        slot.Capacity,
        slot.GetRemainingSeats(),
        slot.CreatedAt);
}
