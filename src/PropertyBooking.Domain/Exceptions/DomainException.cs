namespace PropertyBooking.Domain.Exceptions;

/// <summary>
/// Base exception for domain-level rule violations.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

/// <summary>
/// Thrown when input violates domain validation rules (maps to HTTP 400).
/// </summary>
public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string message) : base(message)
    {
    }
}

/// <summary>
/// Thrown when an operation conflicts with business state or rules (maps to HTTP 409).
/// </summary>
public sealed class DomainConflictException : DomainException
{
    public DomainConflictException(string message) : base(message)
    {
    }
}

/// <summary>
/// Thrown when a requested domain entity cannot be found (maps to HTTP 404).
/// </summary>
public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityName, object key)
        : base($"{entityName} with id '{key}' was not found.")
    {
    }
}
