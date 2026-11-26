using FluentValidation;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Application.Validators;

public sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.RenterEmail)
            .NotEmpty()
            .WithMessage("RenterEmail is required.")
            .MaximumLength(256)
            .WithMessage("RenterEmail must not exceed 256 characters.")
            .EmailAddress()
            .WithMessage("RenterEmail must be a valid email address.");

        RuleFor(x => x.PartySize)
            .InclusiveBetween(Booking.MinPartySize, Booking.MaxPartySize)
            .WithMessage($"PartySize must be between {Booking.MinPartySize} and {Booking.MaxPartySize}.");
    }
}

public sealed class TransitionBookingRequestValidator : AbstractValidator<TransitionBookingRequest>
{
    public TransitionBookingRequestValidator()
    {
        RuleFor(x => x.TargetStatus)
            .IsInEnum()
            .WithMessage("TargetStatus must be a valid booking status.");

        RuleFor(x => x.Actor)
            .IsInEnum()
            .WithMessage("Actor must be either 'Owner' or 'Renter'.");

        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .WithMessage("Reason must not exceed 500 characters.");
    }
}
