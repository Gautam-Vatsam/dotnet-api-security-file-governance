namespace Security.Api.Middleware;

public sealed class RequestGuardMiddleware(RequestDelegate next, ILogger<RequestGuardMiddleware> logger)
{
    private const long MaxRequestBytes = 21 * 1024 * 1024;

    public async Task InvokeAsync(HttpContext context)
    {
        var method = context.Request.Method;
        if (HttpMethods.IsTrace(method) || string.Equals(method, "TRACK", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "CONNECT", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            return;
        }

        if (context.Request.ContentLength is > MaxRequestBytes)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await context.Response.WriteAsJsonAsync(new { title = "Request too large", status = 413 });
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api/files") && HttpMethods.IsPost(method) &&
            !(context.Request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            logger.LogWarning("Rejected non-multipart upload request. CorrelationId={CorrelationId}", context.TraceIdentifier);
            context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            await context.Response.WriteAsJsonAsync(new { title = "Multipart form data is required", status = 415 });
            return;
        }

        await next(context);
    }
}