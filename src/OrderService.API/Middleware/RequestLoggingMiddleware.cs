using System.Diagnostics;

namespace OrderService.API.Middleware;

/// <summary>
/// Middleware for logging HTTP requests and responses.
/// </summary>
public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.TraceIdentifier;
        var method = context.Request.Method;
        var path = context.Request.Path;
        var queryString = context.Request.QueryString;

        _logger.LogInformation(
            "[{RequestId}] --> {Method} {Path}{QueryString}",
            requestId, method, path, queryString);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var statusCode = context.Response.StatusCode;
            var elapsed = stopwatch.ElapsedMilliseconds;

            var logLevel = statusCode >= 500 ? LogLevel.Error :
                          statusCode >= 400 ? LogLevel.Warning :
                          LogLevel.Information;

            _logger.Log(logLevel,
                "[{RequestId}] <-- {Method} {Path} {StatusCode} in {ElapsedMs}ms",
                requestId, method, path, statusCode, elapsed);

            if (elapsed > 1000)
            {
                _logger.LogWarning(
                    "[{RequestId}] Slow request detected: {Method} {Path} took {ElapsedMs}ms",
                    requestId, method, path, elapsed);
            }
        }
    }
}
