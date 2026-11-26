using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Application.Services;
using PropertyBooking.Application.Validators;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.UnitTests.Application;

public class ShowingSlotServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly IShowingSlotRepository _slotRepository = Substitute.For<IShowingSlotRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly ShowingSlotService _service;

    public ShowingSlotServiceTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _service = new ShowingSlotService(
            _slotRepository,
            _unitOfWork,
            _dateTimeProvider,
            new CreateSlotRequestValidator(_dateTimeProvider),
            new GetSlotsQueryValidator(),
            NullLogger<ShowingSlotService>.Instance);
    }

    [Fact]
    public async Task CreateSlotAsync_ValidRequest_SavesAndReturnsResponse()
    {
        var request = new CreateSlotRequest(Guid.NewGuid(), Now.AddHours(3), 45, 6);

        var result = await _service.CreateSlotAsync(request);

        Assert.Equal(request.PropertyId, result.PropertyId);
        Assert.Equal(6, result.RemainingSeats);
        await _slotRepository.Received(1).AddAsync(Arg.Any<ShowingSlot>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetSlotsAsync_PageSizeAbove100_ThrowsValidationException()
    {
        var query = new GetSlotsQuery(Page: 1, PageSize: 101);

        await Assert.ThrowsAsync<ValidationException>(() => _service.GetSlotsAsync(query));
    }

    [Fact]
    public async Task GetSlotsAsync_ValidQuery_ReturnsPagedResponseWithRemainingSeats()
    {
        var slot = new ShowingSlot(Guid.NewGuid(), Now.AddHours(2), 30, 5, Now);
        slot.AddBooking("a@example.com", 2, Now);

        _slotRepository.GetFilteredAsync(null, null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns((new List<ShowingSlot> { slot }, 1));

        var result = await _service.GetSlotsAsync(new GetSlotsQuery());

        Assert.Single(result.Items);
        Assert.Equal(3, result.Items[0].RemainingSeats);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.TotalPages);
    }
}
