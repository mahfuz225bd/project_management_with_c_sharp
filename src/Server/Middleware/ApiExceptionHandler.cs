using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Domain;

namespace ProjectManagement.Server.Middleware;

/// <summary>Maps expected application errors to safe RFC 7807 responses without leaking internals.</summary>
internal sealed partial class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            DomainValidationException => (StatusCodes.Status400BadRequest, "Validation failed", "One or more values are invalid."),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Not found", "The requested record was not found."),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Forbidden", "You are not allowed to perform this action."),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Conflict", "The operation cannot be completed in the current state."),
            _ => (0, string.Empty, string.Empty)
        };

        if (status == 0)
            return false;

        HandledException(logger, exception, status);
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Handled API exception as {StatusCode}.")]
    private static partial void HandledException(ILogger logger, Exception exception, int statusCode);
}
