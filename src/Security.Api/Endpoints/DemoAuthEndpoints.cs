using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Security.Api.Endpoints;

public static class DemoAuthEndpoints
{
    private static readonly Guid DemoUserId = Guid.Parse("5a75a08f-99d4-4682-95e6-7b1e087bb3cf");

    public static IEndpointRouteBuilder MapDemoAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/security/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { requestToken = tokens.RequestToken });
        }).WithTags("Security");

        var group = app.MapGroup("/api/demo").WithTags("Development Demo Authentication");
        group.MapPost("/session", async (HttpContext context) =>
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, DemoUserId.ToString()),
                new Claim(ClaimTypes.Name, "Local Demo User"),
                new Claim(ClaimTypes.Email, "demo.local@example.test"),
                new Claim("permission", "files.read"),
                new Claim("permission", "files.upload"),
                new Claim("permission", "files.download"),
                new Claim("permission", "files.delete"),
                new Claim("permission", "audit.read")
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
                new AuthenticationProperties { IsPersistent = false, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2) });
            return Results.Ok(new { authenticated = true, name = "Local Demo User" });
        });
        group.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Ok(new { authenticated = false });
        }).RequireAuthorization();
        group.MapGet("/me", (ClaimsPrincipal principal) => Results.Ok(new
        {
            authenticated = principal.Identity?.IsAuthenticated ?? false,
            name = principal.Identity?.Name,
            permissions = principal.FindAll("permission").Select(x => x.Value)
        }));
        return app;
    }
}