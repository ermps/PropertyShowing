using PropertyBooking.Application.DTOs;

namespace PropertyBooking.Application.Interfaces;

public interface IShowingSlotService
{
    Task<ShowingSlotResponse> CreateSlotAsync(CreateSlotRequest request, CancellationToken cancellationToken = default);
    Task<PagedResponse<ShowingSlotResponse>> GetSlotsAsync(GetSlotsQuery query, CancellationToken cancellationToken = default);
}
