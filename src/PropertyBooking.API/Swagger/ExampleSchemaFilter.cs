using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using PropertyBooking.Application.DTOs;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PropertyBooking.API.Swagger;

/// <summary>
/// Populates realistic example payloads for request DTOs in Swagger / OpenAPI documentation.
/// </summary>
public sealed class ExampleSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type == typeof(CreateSlotRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["propertyId"] = new OpenApiString("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                ["startsAt"] = new OpenApiString(DateTimeOffset.UtcNow.AddDays(2).ToString("O")),
                ["durationMinutes"] = new OpenApiInteger(45),
                ["capacity"] = new OpenApiInteger(5)
            };
        }
        else if (context.Type == typeof(CreateBookingRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["renterEmail"] = new OpenApiString("alex.morgan@example.com"),
                ["partySize"] = new OpenApiInteger(2)
            };
        }
        else if (context.Type == typeof(TransitionBookingRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["targetStatus"] = new OpenApiString("Cancelled"),
                ["actor"] = new OpenApiString("Renter"),
                ["reason"] = new OpenApiString("Schedule conflict")
            };
        }
    }
}
