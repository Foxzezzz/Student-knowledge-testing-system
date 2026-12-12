using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KnowledgeTesting.Api.Services;

/// <summary>Ошибки обращения к базе данных превращаются в понятный ответ 503 без технических подробностей.</summary>
public sealed class DatabaseExceptionHandler : IExceptionHandler
{
    private readonly ILogger<DatabaseExceptionHandler> logger;

    public DatabaseExceptionHandler(ILogger<DatabaseExceptionHandler> logger)
    {
        this.logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not (DbUpdateException or NpgsqlException or TimeoutException))
            return false;

        logger.LogError(exception, "Database error while handling {Path}", httpContext.Request.Path);
        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails { Title = "База данных временно недоступна. Повторите запрос позже.", Status = 503 },
            cancellationToken);
        return true;
    }
}
