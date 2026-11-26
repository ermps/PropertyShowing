using FluentValidation;
using PropertyBooking.Application.DTOs;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Application.Validators;

public sealed class CreateSlotRequestValidator : AbstractValidator<CreateSlotRequest>
{
    public CreateSlotRequestValidator(IDateTimeProvider dateTimeProvider)
    {
        RuleFor(x => x.PropertyId)
            .NotEmpty()
            .WithMessage("PropertyId must be a non-empty GUID.");

        RuleFor(x => x.StartsAt)
            .Must(startsAt => startsAt > dateTimeProvider.UtcNow)
            .WithMessage("StartsAt must be in the future.");

        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(ShowingSlot.MinDurationMinutes, ShowingSlot.MaxDurationMinutes)
            .WithMessage($"DurationMinutes must be between {ShowingSlot.MinDurationMinutes} and {ShowingSlot.MaxDurationMinutes}.");

        RuleFor(x => x.Capacity)
            .InclusiveBetween(ShowingSlot.MinCapacity, ShowingSlot.MaxCapacity)
            .WithMessage($"Capacity must be between {ShowingSlot.MinCapacity} and {ShowingSlot.MaxCapacity}.");
    }
}

public sealed class GetSlotsQueryValidator : AbstractValidator<GetSlotsQuery>
{
    public const int MaxPageSize = 100;

    public GetSlotsQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage($"PageSize must be between 1 and {MaxPageSize}.");

        RuleFor(x => x)
            .Must(x => !x.From.HasValue || !x.To.HasValue || x.From.Value <= x.To.Value)
            .WithMessage("'from' must be less than or equal to 'to'.");
    }
}
