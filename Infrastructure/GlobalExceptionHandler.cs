using Microsoft.AspNetCore.Diagnostics;

namespace ECommerceTrainingApi.Infrastructure;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ApiException apiException =>
                (apiException.StatusCode, apiException.Title, apiException.Message),
            _ =>
                (StatusCodes.Status500InternalServerError,
                    "Unexpected server error",
                    "An unexpected error occurred. Use the traceId when reviewing server logs.")
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", httpContext.TraceIdentifier);
        }
        else
        {
            logger.LogWarning(exception, "Request failed with status {StatusCode}. TraceId: {TraceId}",
                statusCode, httpContext.TraceIdentifier);
        }

        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: httpContext.Request.Path,
            extensions: new Dictionary<string, object?>
            {
                ["traceId"] = httpContext.TraceIdentifier
            }).ExecuteAsync(httpContext);

        return true;
    }
}
