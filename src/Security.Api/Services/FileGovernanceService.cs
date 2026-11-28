using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Security.Api.Data;
using Security.Api.Models;
using Security.Api.Security;
using Security.Api.Storage;

namespace Security.Api.Services;

public sealed class FileGovernanceService(
    SecurityDbContext db,
    FileSignatureValidator validator,
    IPrivateFileStore store,
    ILogger<FileGovernanceService> logger)
{
    public async Task<FileRecord> UploadAsync(Guid ownerId, IFormFile file, string? correlationId, string? ipAddress, CancellationToken ct)
    {
        var validated = await validator.ValidateAsync(file, ct);
        await using var source = file.OpenReadStream();
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(source, ct)).ToLowerInvariant();
        source.Position = 0;

        var id = Guid.NewGuid();
        var storageKey = id.ToString("N") + validated.Extension;
        await store.SaveAsync(storageKey, source, ct);

        try
        {
            var record = new FileRecord
            {
                Id = id,
                OwnerId = ownerId,
                StorageKey = storageKey,
                OriginalFileName = validated.SafeFileName,
                Extension = validated.Extension,
                ContentType = validated.ContentType,
                SizeBytes = file.Length,
                Sha256 = hash,
                IsQuarantined = false
            };
            db.Files.Add(record);
            db.SecurityAudit.Add(new SecurityAuditRecord
            {
                ActorId = ownerId,
                FileId = id,
                EventType = "FileUploaded",
                CorrelationId = correlationId,
                Details = "SizeBytes=" + file.Length,
            });
            await db.SaveChangesAsync(ct);
            return record;
        }
        catch
        {
            await store.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }
    }

    public async Task<(FileRecord Record, Stream Content)> OpenForDownloadAsync(Guid ownerId, Guid fileId, string? correlationId, string? ipAddress, CancellationToken ct)
    {
        var record = await db.Files.SingleOrDefaultAsync(x =>
            x.Id == fileId && x.OwnerId == ownerId && !x.IsQuarantined, ct);
        if (record is null) throw new FileNotFoundException("File was not found.");

        var stream = await store.OpenReadAsync(record.StorageKey, ct);
        db.SecurityAudit.Add(new SecurityAuditRecord
        {
            ActorId = ownerId,
            FileId = fileId,
            EventType = "FileDownloaded",
            CorrelationId = correlationId
        });
        await db.SaveChangesAsync(ct);
        return (record, stream);
    }

    public async Task<bool> DeleteAsync(Guid ownerId, Guid fileId, string? correlationId, CancellationToken ct)
    {
        var record = await db.Files.SingleOrDefaultAsync(x => x.Id == fileId && x.OwnerId == ownerId, ct);
        if (record is null) return false;

        await store.DeleteAsync(record.StorageKey, ct);
        db.Files.Remove(record);
        db.SecurityAudit.Add(new SecurityAuditRecord
        {
            ActorId = ownerId,
            FileId = fileId,
            EventType = "FileDeleted",
            CorrelationId = correlationId
        });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("File {FileId} deleted by owner {OwnerId}.", fileId, ownerId);
        return true;
    }
}