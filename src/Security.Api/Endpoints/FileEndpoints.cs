using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Security.Api.Data;
using Security.Api.Services;

namespace Security.Api.Endpoints;

public static class FileEndpoints
{
    public static IEndpointRouteBuilder MapFileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/files").WithTags("File Governance").RequireAuthorization();

        group.MapPost("/", async (
            HttpRequest request,
            ClaimsPrincipal principal,
            FileGovernanceService files,
            CancellationToken ct) =>
        {
            var owner = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(owner, out var ownerId)) return (IResult)Results.Unauthorized();

            var form = await request.ReadFormAsync(ct);
            var file = form.Files.GetFile("file");
            if (file is null) return (IResult)Results.BadRequest(new { error = "Choose a file to upload." });

            var record = await files.UploadAsync(ownerId, file, request.HttpContext.TraceIdentifier,
                request.HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
            return (IResult)Results.Created("/api/files/" + record.Id, new
            {
                record.Id, record.OriginalFileName, record.ContentType,
                record.SizeBytes, record.Sha256, record.UploadedAtUtc
            });
        })
        .RequireAuthorization("files.upload")
        .RequireRateLimiting("uploads")
        .WithName("UploadFile");

        group.MapGet("/", async (ClaimsPrincipal principal, SecurityDbContext db, CancellationToken ct) =>
        {
            var owner = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(owner, out var ownerId)) return (IResult)Results.Unauthorized();

            var result = await db.Files.AsNoTracking()
                .Where(x => x.OwnerId == ownerId && !x.IsQuarantined)
                .OrderByDescending(x => x.UploadedAtUtc)
                .Select(x => new
                {
                    x.Id, x.OriginalFileName, x.Extension, x.ContentType,
                    x.SizeBytes, x.Sha256, x.UploadedAtUtc
                }).Take(100).ToListAsync(ct);
            return (IResult)Results.Ok(result);
        }).RequireAuthorization("files.read").WithName("ListFiles");

        group.MapGet("/{id:guid}/download", async (
            Guid id,
            ClaimsPrincipal principal,
            FileGovernanceService files,
            HttpContext context,
            CancellationToken ct) =>
        {
            var owner = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(owner, out var ownerId)) return (IResult)Results.Unauthorized();

            var result = await files.OpenForDownloadAsync(ownerId, id, context.TraceIdentifier,
                context.Connection.RemoteIpAddress?.ToString(), ct);
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return (IResult)Results.File(result.Content, result.Record.ContentType,
                result.Record.OriginalFileName, enableRangeProcessing: true);
        }).RequireAuthorization("files.download").WithName("DownloadFile");

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            FileGovernanceService files,
            HttpContext context,
            CancellationToken ct) =>
        {
            var owner = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(owner, out var ownerId)) return (IResult)Results.Unauthorized();
            var deleted = await files.DeleteAsync(ownerId, id, context.TraceIdentifier, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization("files.delete").WithName("DeleteFile");

        group.MapGet("/audit", async (ClaimsPrincipal principal, SecurityDbContext db, CancellationToken ct) =>
        {
            var owner = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(owner, out var ownerId)) return (IResult)Results.Unauthorized();
            var events = await db.SecurityAudit.AsNoTracking()
                .Where(x => x.ActorId == ownerId)
                .OrderByDescending(x => x.OccurredAtUtc).Take(50)
                .Select(x => new { x.Id, x.EventType, x.FileId, x.CorrelationId, x.OccurredAtUtc, x.Details })
                .ToListAsync(ct);
            return (IResult)Results.Ok(events);
        }).RequireAuthorization("audit.read").WithName("ListFileAudit");

        return app;
    }
}