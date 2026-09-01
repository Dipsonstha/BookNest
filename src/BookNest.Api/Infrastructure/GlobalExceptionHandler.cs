using BookNest.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Api.Infrastructure;

/// <summary>
/// The single place an unhandled exception becomes an HTTP response.
///
/// Two rules, both of which the legacy PHP backend broke (audit E-17): every failure gets a
/// correct status code, and no failure leaks internal detail to the caller. Deliberate domain
/// refusals carry their message through because they were written for the user; everything
/// else is a bug, so it is logged in full and reported as a bare 500.
/// </summary>
internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger)
    {
        this.problemDetailsService = problemDetailsService;
        this.logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail, errorCode) = Describe(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception on {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation(
                "Request refused on {Method} {Path}: {ErrorCode} - {Message}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                errorCode,
                exception.Message);
        }

        httpContext.Response.StatusCode = status;

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}",
        };
        problemDetails.Extensions["errorCode"] = errorCode;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails,
        });
    }

    private static (int Status, string Title, string Detail, string ErrorCode) Describe(Exception exception) =>
        exception switch
        {
            NotFoundException e =>
                (StatusCodes.Status404NotFound, "Not found", e.Message, e.ErrorCode),

            ForbiddenException e =>
                (StatusCodes.Status403Forbidden, "Forbidden", e.Message, e.ErrorCode),

            ConflictException e =>
                (StatusCodes.Status409Conflict, "Conflict", e.Message, e.ErrorCode),

            BusinessRuleException e =>
                (StatusCodes.Status422UnprocessableEntity, "Request rejected", e.Message, e.ErrorCode),

            // Defensive: a DomainException subtype added later without a case here still
            // gets a sane status rather than being reported as a server fault.
            DomainException e =>
                (StatusCodes.Status400BadRequest, "Request rejected", e.Message, e.ErrorCode),

            OperationCanceledException =>
                (StatusCodesExtra.Status499ClientClosedRequest, "Client closed request",
                 "The request was cancelled by the caller.", "request_cancelled"),

            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred",
                 "The request could not be completed. Quote the trace id when reporting this.",
                 "internal_error"),
        };
}

internal static class StatusCodesExtra
{
    /// <summary>nginx's non-standard code for a client that hung up; not in <see cref="StatusCodes"/>.</summary>
    public const int Status499ClientClosedRequest = 499;
}
