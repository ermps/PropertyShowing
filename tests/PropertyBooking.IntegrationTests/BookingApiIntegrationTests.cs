using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Domain.Enums;

namespace PropertyBooking.IntegrationTests;

public class BookingApiIntegrationTests : IAsyncLifetime
{
    private readonly TestWebApplicationFactory _factory = new();
    private HttpClient _client = null!;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task InitializeAsync()
    {
        await _factory.InitializeAsync();
        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task CreateSlot_ValidRequest_Returns201WithFullRemainingSeats()
    {
        var request = new CreateSlotRequest(
            Guid.NewGuid(),
            _factory.DateTimeProvider.UtcNow.AddDays(1),
            DurationMinutes: 45,
            Capacity: 8);

        var response = await _client.PostAsJsonAsync("/slots", request, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ShowingSlotResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(request.PropertyId, created.PropertyId);
        Assert.Equal(8, created.Capacity);
        Assert.Equal(8, created.RemainingSeats);
    }

    [Fact]
    public async Task CreateSlot_InvalidRequest_Returns400ValidationProblemDetails()
    {
        var request = new CreateSlotRequest(
            Guid.Empty,
            _factory.DateTimeProvider.UtcNow.AddMinutes(-10),
            DurationMinutes: 10,
            Capacity: 25);

        var response = await _client.PostAsJsonAsync("/slots", request, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.Count >= 3);
    }

    [Fact]
    public async Task GetSlots_FiltersAndSortsAscending_AndRejectsPageSizeOver100()
    {
        var propertyA = Guid.NewGuid();
        var propertyB = Guid.NewGuid();
        var baseTime = _factory.DateTimeProvider.UtcNow;

        await _client.PostAsJsonAsync("/slots", new CreateSlotRequest(propertyA, baseTime.AddHours(5), 30, 5), JsonOptions);
        await _client.PostAsJsonAsync("/slots", new CreateSlotRequest(propertyA, baseTime.AddHours(2), 30, 5), JsonOptions);
        await _client.PostAsJsonAsync("/slots", new CreateSlotRequest(propertyB, baseTime.AddHours(3), 30, 5), JsonOptions);

        var response = await _client.GetAsync($"/slots?propertyId={propertyA}&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<ShowingSlotResponse>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.Equal(2, paged.TotalCount);
        Assert.True(paged.Items[0].StartsAt < paged.Items[1].StartsAt);

        var badPageSizeResponse = await _client.GetAsync("/slots?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, badPageSizeResponse.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_EnforcesDuplicateAndCapacity_AndCancellationReleasesSeats()
    {
        var slotResp = await _client.PostAsJsonAsync(
            "/slots",
            new CreateSlotRequest(Guid.NewGuid(), _factory.DateTimeProvider.UtcNow.AddHours(4), 30, 4),
            JsonOptions);
        var slot = (await slotResp.Content.ReadFromJsonAsync<ShowingSlotResponse>(JsonOptions))!;

        var bookingResp = await _client.PostAsJsonAsync(
            $"/slots/{slot.Id}/bookings",
            new CreateBookingRequest("alex@example.com", 3),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, bookingResp.StatusCode);
        var booking = (await bookingResp.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions))!;
        Assert.Equal(BookingStatus.Confirmed, booking.Status);

        // Duplicate active booking by same renter -> 409
        var duplicateResp = await _client.PostAsJsonAsync(
            $"/slots/{slot.Id}/bookings",
            new CreateBookingRequest("ALEX@example.com", 1),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResp.StatusCode);

        // Overbooking by another renter (2 > 1 remaining) -> 409
        var overbookResp = await _client.PostAsJsonAsync(
            $"/slots/{slot.Id}/bookings",
            new CreateBookingRequest("sam@example.com", 2),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, overbookResp.StatusCode);

        // Cancel first booking -> releases 3 seats
        var cancelResp = await _client.PostAsJsonAsync(
            $"/bookings/{booking.Id}/transitions",
            new TransitionBookingRequest(BookingStatus.Cancelled, BookingActor.Renter, "Cannot attend"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);

        // Now Sam can book 2 seats
        var samResp = await _client.PostAsJsonAsync(
            $"/slots/{slot.Id}/bookings",
            new CreateBookingRequest("sam@example.com", 2),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, samResp.StatusCode);
    }

    [Fact]
    public async Task TransitionsAndHistory_EnforcesActorAndTimingRules_AndReturnsFullHistory()
    {
        var start = _factory.DateTimeProvider.UtcNow.AddHours(3);
        var slotResp = await _client.PostAsJsonAsync(
            "/slots",
            new CreateSlotRequest(Guid.NewGuid(), start, 30, 5),
            JsonOptions);
        var slot = (await slotResp.Content.ReadFromJsonAsync<ShowingSlotResponse>(JsonOptions))!;

        var bookingResp = await _client.PostAsJsonAsync(
            $"/slots/{slot.Id}/bookings",
            new CreateBookingRequest("taylor@example.com", 2),
            JsonOptions);
        var booking = (await bookingResp.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions))!;

        // Owner cannot mark Attended before slot starts -> 409
        var earlyAttend = await _client.PostAsJsonAsync(
            $"/bookings/{booking.Id}/transitions",
            new TransitionBookingRequest(BookingStatus.Attended, BookingActor.Owner, "Early"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, earlyAttend.StatusCode);

        // Advance time past slot start
        _factory.DateTimeProvider.UtcNow = start.AddMinutes(10);

        // Renter cannot mark Attended -> 409
        var renterAttend = await _client.PostAsJsonAsync(
            $"/bookings/{booking.Id}/transitions",
            new TransitionBookingRequest(BookingStatus.Attended, BookingActor.Renter, "I am here"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, renterAttend.StatusCode);

        // Owner marks Attended -> 200
        var ownerAttend = await _client.PostAsJsonAsync(
            $"/bookings/{booking.Id}/transitions",
            new TransitionBookingRequest(BookingStatus.Attended, BookingActor.Owner, "Checked in"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, ownerAttend.StatusCode);

        // Final state cannot transition again -> 409
        var secondTransition = await _client.PostAsJsonAsync(
            $"/bookings/{booking.Id}/transitions",
            new TransitionBookingRequest(BookingStatus.NoShow, BookingActor.Owner, "Mistake"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, secondTransition.StatusCode);

        // History contains creation + Attended transition
        var historyResp = await _client.GetAsync($"/bookings/{booking.Id}/history");
        Assert.Equal(HttpStatusCode.OK, historyResp.StatusCode);
        var history = await historyResp.Content.ReadFromJsonAsync<List<BookingHistoryResponse>>(JsonOptions);
        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
        Assert.Null(history[0].PreviousStatus);
        Assert.Equal(BookingStatus.Confirmed, history[0].NewStatus);
        Assert.Equal(BookingStatus.Confirmed, history[1].PreviousStatus);
        Assert.Equal(BookingStatus.Attended, history[1].NewStatus);
        Assert.Equal(BookingActor.Owner, history[1].Actor);
    }

    [Fact]
    public async Task NonExistentResources_Return404ProblemDetails()
    {
        var missingId = Guid.NewGuid();

        var bookingResp = await _client.PostAsJsonAsync(
            $"/slots/{missingId}/bookings",
            new CreateBookingRequest("a@example.com", 1),
            JsonOptions);
        Assert.Equal(HttpStatusCode.NotFound, bookingResp.StatusCode);

        var transitionResp = await _client.PostAsJsonAsync(
            $"/bookings/{missingId}/transitions",
            new TransitionBookingRequest(BookingStatus.Cancelled, BookingActor.Renter),
            JsonOptions);
        Assert.Equal(HttpStatusCode.NotFound, transitionResp.StatusCode);

        var historyResp = await _client.GetAsync($"/bookings/{missingId}/history");
        Assert.Equal(HttpStatusCode.NotFound, historyResp.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_ConcurrentRequestsForLastSeats_NeverOverbooks()
    {
        var propertyId = Guid.NewGuid();
        var slotResp = await _client.PostAsJsonAsync(
            "/slots",
            new CreateSlotRequest(propertyId, _factory.DateTimeProvider.UtcNow.AddDays(1), 60, Capacity: 3),
            JsonOptions);
        var slot = (await slotResp.Content.ReadFromJsonAsync<ShowingSlotResponse>(JsonOptions))!;

        const int concurrentRequests = 10;
        var tasks = Enumerable.Range(1, concurrentRequests)
            .Select(i => _client.PostAsJsonAsync(
                $"/slots/{slot.Id}/bookings",
                new CreateBookingRequest($"renter{i}@example.com", PartySize: 1),
                JsonOptions))
            .ToArray();

        var responses = await Task.WhenAll(tasks);

        var createdCount = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        var conflictCount = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);

        Assert.Equal(3, createdCount);
        Assert.Equal(concurrentRequests - 3, conflictCount);

        var slotsResp = await _client.GetFromJsonAsync<PagedResponse<ShowingSlotResponse>>(
            $"/slots?propertyId={propertyId}", JsonOptions);
        Assert.NotNull(slotsResp);
        var updatedSlot = Assert.Single(slotsResp.Items);
        Assert.Equal(0, updatedSlot.RemainingSeats);
    }
}
