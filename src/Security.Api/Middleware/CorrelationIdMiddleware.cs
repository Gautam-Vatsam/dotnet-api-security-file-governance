using System.Text.RegularExpressions;

namespace Security.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private static readonly Regex ValidId = new("^[A-Za-z0-9._-]{1,64}$", RegexOptions.Compiled);

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        var correlationId = supplied is not null && ValidId.IsMatch(supplied)
            ? supplied : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Items["CorrelationId"] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Correlation-ID"] = correlationId;
            return Task.CompletedTask;
        });

        await next(context);
    }
}