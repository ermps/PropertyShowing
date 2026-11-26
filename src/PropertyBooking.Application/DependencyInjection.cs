using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PropertyBooking.Application.Interfaces;
using PropertyBooking.Application.Services;
using PropertyBooking.Application.Validators;

namespace PropertyBooking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateSlotRequestValidator>();
        services.AddScoped<IShowingSlotService, ShowingSlotService>();
        services.AddScoped<IBookingService, BookingService>();

        return services;
    }
}
