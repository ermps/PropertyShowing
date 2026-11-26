namespace PropertyBooking.Application.Interfaces;

/// <summary>
/// Abstraction for retrieving the current UTC time to support deterministic testing.
/// </summary>
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
