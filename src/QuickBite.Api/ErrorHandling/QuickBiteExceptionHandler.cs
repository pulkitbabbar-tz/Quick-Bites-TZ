using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Domain.Common;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Api.ErrorHandling;

/// <summary>
/// THE one place where exceptions become HTTP responses (brief NFR: one global IExceptionHandler,
/// no try/catch in controllers). Every error leaves as RFC 9457 ProblemDetails JSON with a traceId.
///
///   DomainValidationException     -> 400  request values broke a basic rule
///   NotFoundException             -> 404  restaurant / customer / order / dish does not exist
///   ConflictException             -> 409  duplicate email, illegal status change
///   DbUpdateConcurrencyException  -> 409  someone else changed the same row first
///   BusinessRuleException         -> 422  restaurant closed, dish unavailable / from another restaurant
///   anything else                 -> 500  logged with details, client gets a generic message
/// </summary>
public sealed partial class QuickBiteExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<QuickBiteExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int status, string title, string detail) = exception switch
        {
            DomainValidationException e => (StatusCodes.Status400BadRequest, "Invalid request", e.Message),
            NotFoundException e => (StatusCodes.Status404NotFound, "Not found", e.Message),
            ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict",
                "The resource was changed by another request at the same time. Reload it and try again."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg } =>
                (StatusCodes.Status409Conflict, "Conflict", DescribeUniqueViolation(pg)),
            BusinessRuleException e => (StatusCodes.Status422UnprocessableEntity, "Business rule violated", e.Message),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error",
                "An unexpected error occurred. Quote the traceId if you contact support.")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnexpectedError(logger, exception, httpContext.Request.Method, httpContext.Request.Path, httpContext.TraceIdentifier);

            if (environment.IsDevelopment())
            {
                detail = exception.ToString(); // full details only on a developer machine, never in production
            }
        }

        ProblemDetails problem = new()
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}",
            Instance = httpContext.Request.Path
        };

        if (exception is BusinessRuleException { ProblemDishes.Count: > 0 } rule)
        {
            problem.Extensions["problemDishes"] = rule.ProblemDishes; // US-10 AC6: name the problem dishes
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    /// <summary>
    /// The handler already checks for a duplicate email before inserting. This covers the race where two
    /// identical sign-ups pass that check at the same moment: the unique index rejects the second INSERT.
    /// </summary>
    private static string DescribeUniqueViolation(PostgresException exception) =>
        exception.ConstraintName == DatabaseConstraints.CustomerEmailUniqueIndex
            ? "A customer with this email address already exists."
            : "A record with the same unique value already exists.";

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error,
        Message = "Unexpected error while handling {Method} {Path} (traceId {TraceId})")]
    private static partial void LogUnexpectedError(ILogger logger, Exception exception, string method, string path, string traceId);
}
