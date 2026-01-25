using System.Net;
using System.Text.Json;
using FluentValidation;
using OrderService.Domain.Exceptions;

namespace OrderService.API.Middleware;

/// <summary>
/// Middleware for global exception handling.
/// Converts exceptions to appropriate HTTP responses.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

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
        var (statusCode, error) = exception switch
        {
            EntityNotFoundException ex => (
                HttpStatusCode.NotFound,
                new ErrorResponse("NOT_FOUND", ex.Message)),

            DomainException ex => (
                HttpStatusCode.BadRequest,
                new ErrorResponse(ex.Code, ex.Message)),

            ValidationException ex => (
                HttpStatusCode.BadRequest,
                new ErrorResponse("VALIDATION_ERROR", string.Join("; ", ex.Errors.Select(e => e.ErrorMessage)))),

            ArgumentException ex => (
                HttpStatusCode.BadRequest,
                new ErrorResponse("INVALID_ARGUMENT", ex.Message)),

            OperationCanceledException => (
                HttpStatusCode.RequestTimeout,
                new ErrorResponse("REQUEST_CANCELLED", "The request was cancelled")),

            _ => (
                HttpStatusCode.InternalServerError,
                new ErrorResponse("INTERNAL_ERROR", "An unexpected error occurred"))
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning("Request failed: {StatusCode} - {Error}", statusCode, error.Message);
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var json = JsonSerializer.Serialize(error, JsonOptions);
        await context.Response.WriteAsync(json);
    }
}

/// <summary>
/// Standard error response structure.
/// </summary>
public sealed record ErrorResponse(string Code, string Message);
