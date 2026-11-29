using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application;
using ProjectManagement.Domain;

namespace ProjectManagement.Server.Middleware;

/// <summary>Maps expected application errors to safe RFC 7807 responses without leaking internals.</summary>
internal sealed partial class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            DuplicateEmployeeException => (StatusCodes.Status409Conflict, "Duplicate Employee", "Username or email address is already in use."),
            DuplicateProjectCategoryException => (StatusCodes.Status409Conflict, "Duplicate category", "Category name is already in use."),
            DomainValidationException => (StatusCodes.Status400BadRequest, "Validation failed", "One or more values are invalid."),
            CentralDatabaseUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Service unavailable", "The central database is not configured or reachable."),
            CentralDatabaseSchemaException => (StatusCodes.Status503ServiceUnavailable, "Database setup required", "The database is missing required application migrations. Back up the database, then apply the reviewed authentication migration."),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Not found", "The requested record was not found."),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Forbidden", "You are not allowed to perform this action."),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Conflict", "The operation cannot be completed in the current state."),
            _ => (0, string.Empty, string.Empty)
        };

        if (status == 0)
            return false;

        if (exception is CentralDatabaseUnavailableException)
            DatabaseUnavailable(logger);
        else if (exception is CentralDatabaseSchemaException)
            DatabaseSchemaMissing(logger);
        else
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

    [LoggerMessage(Level = LogLevel.Error, Message = "Central database is not configured or reachable.")]
    private static partial void DatabaseUnavailable(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Central database is reachable, but required application schema is missing. Apply the reviewed database migration; no credentials or row data were logged.")]
    private static partial void DatabaseSchemaMissing(ILogger logger);
}
