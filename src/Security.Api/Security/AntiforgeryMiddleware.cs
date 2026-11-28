using Microsoft.AspNetCore.Antiforgery;

namespace Security.Api.Security;

public sealed class AntiforgeryMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        var unsafeMethod = HttpMethods.IsPost(context.Request.Method) ||
            HttpMethods.IsPut(context.Request.Method) || HttpMethods.IsPatch(context.Request.Method) ||
            HttpMethods.IsDelete(context.Request.Method);

        if (unsafeMethod && context.Request.Path.StartsWithSegments("/api"))
        {
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new { title = "Invalid anti-forgery token", status = 400 });
                return;
            }
        }
        await next(context);
    }
}