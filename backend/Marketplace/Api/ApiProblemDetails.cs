using Marketplace.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Marketplace.Api;

/// <summary>
/// Turns an unhandled exception on an <c>/api</c> route into an RFC 9457 problem document.
/// </summary>
/// <remarks>
/// <para>Registered only inside the <c>/api</c> pipeline branch. Every CMS route keeps the
/// application's existing behaviour - <c>UseExceptionHandler("/Home/Error")</c> and
/// <c>UseStatusCodePagesWithReExecute("/home/pagenotfound")</c>, both of which render Razor
/// views. An API client receiving HTML instead of JSON cannot act on it.</para>
///
/// <para>Two rules: every failure carries a correct status code, and no failure leaks internal
/// detail. A deliberate domain refusal carries its message through because it was written for
/// the caller; anything else is a bug, so it is logged in full and reported as a bare 500 with
/// a trace identifier the caller can quote.</para>
/// </remarks>
internal sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService problemDetailsService;
    private readonly ILogger<ApiExceptionHandler> logger;

    public ApiExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<ApiExceptionHandler> logger)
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
            // A refusal is not a fault. Logged without the stack trace, and without the
            // message being treated as an error condition for alerting.
            logger.LogInformation(
                "Request refused on {Method} {Path}: {ErrorCode}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                errorCode);
        }

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}",
        };
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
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

            PaymentProviderException e =>
                (StatusCodes.Status503ServiceUnavailable, "Payment provider unavailable", e.Message, e.ErrorCode),

            // Defensive: a MarketplaceException subtype added later without a case here still
            // gets a sane status rather than being reported as a server fault.
            MarketplaceException e =>
                (StatusCodes.Status400BadRequest, "Request rejected", e.Message, e.ErrorCode),

            OperationCanceledException =>
                (499, "Client closed request", "The request was cancelled by the caller.", "request_cancelled"),

            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred",
                 "The request could not be completed. Quote the trace id when reporting this.",
                 "internal_error"),
        };
}
