using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PropertyBooking.Domain.Exceptions;

namespace PropertyBooking.API.Middleware;

/// <summary>
/// Centralized exception handler converting domain, validation, and infrastructure exceptions into ProblemDetails.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        switch (exception)
        {
            case ValidationException validationEx:
                _logger.LogWarning(
                    "Validation failed for {Method} {Path}: {Errors}",
                    context.Request.Method,
                    context.Request.Path,
                    validationEx.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}"));

                var errors = validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

                var validationProblem = new ValidationProblemDetails(errors)
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "One or more validation errors occurred.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = context.Request.Path
                };

                await WriteProblemAsync(context, StatusCodes.Status400BadRequest, validationProblem);
                break;

            case DomainValidationException domainValidationEx:
                _logger.LogWarning(
                    "Domain validation error for {Method} {Path}: {Message}",
                    context.Request.Method, context.Request.Path, domainValidationEx.Message);

                await WriteProblemAsync(context, StatusCodes.Status400BadRequest, new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Bad Request",
                    Detail = domainValidationEx.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Instance = context.Request.Path
                });
                break;

            case EntityNotFoundException notFoundEx:
                _logger.LogWarning(
                    "Resource not found for {Method} {Path}: {Message}",
                    context.Request.Method, context.Request.Path, notFoundEx.Message);

                await WriteProblemAsync(context, StatusCodes.Status404NotFound, new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                    Title = "Not Found",
                    Detail = notFoundEx.Message,
                    Status = StatusCodes.Status404NotFound,
                    Instance = context.Request.Path
                });
                break;

            case DomainConflictException conflictEx:
                _logger.LogWarning(
                    "Business conflict for {Method} {Path}: {Message}",
                    context.Request.Method, context.Request.Path, conflictEx.Message);

                await WriteProblemAsync(context, StatusCodes.Status409Conflict, new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                    Title = "Conflict",
                    Detail = conflictEx.Message,
                    Status = StatusCodes.Status409Conflict,
                    Instance = context.Request.Path
                });
                break;

            case DbUpdateException dbEx when IsUniqueConstraintViolation(dbEx):
                _logger.LogWarning(
                    dbEx,
                    "Database unique constraint conflict for {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                await WriteProblemAsync(context, StatusCodes.Status409Conflict, new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                    Title = "Conflict",
                    Detail = "A conflicting active booking already exists for this renter and slot.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = context.Request.Path
                });
                break;

            default:
                _logger.LogError(
                    exception,
                    "Unhandled exception for {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                    Title = "An unexpected error occurred.",
                    Detail = "An internal server error occurred. Please try again later.",
                    Status = StatusCodes.Status500InternalServerError,
                    Instance = context.Request.Path
                });
                break;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        return ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        ProblemDetails problem)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: "application/problem+json");
    }
}
