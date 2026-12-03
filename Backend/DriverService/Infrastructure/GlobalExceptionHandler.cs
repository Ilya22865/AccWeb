using System.Data.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace DriverService.Infrastructure;

/// <summary>
/// Переводит исключения приложения в HTTP-статусы и единый ProblemDetails-ответ.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var statusCode = exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            ForbiddenException => StatusCodes.Status403Forbidden,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            ConflictException => StatusCodes.Status409Conflict,
            DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
            DbUpdateException { InnerException: DbException { SqlState: "23505" } } =>
                StatusCodes.Status409Conflict,
            DomainException => StatusCodes.Status400BadRequest,
            ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            logger.LogWarning(
                "Request failed with {StatusCode}: {ExceptionType}: {Message}",
                statusCode,
                exception.GetType().Name,
                exception.Message
            );
        }

        var title =
            statusCode == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred"
                : exception.Message;

        await Results.Problem(statusCode: statusCode, title: title).ExecuteAsync(httpContext);

        return true;
    }
}
