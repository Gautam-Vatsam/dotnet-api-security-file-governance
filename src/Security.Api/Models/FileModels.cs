namespace Security.Api.Models;

public sealed class FileRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateTimeOffset UploadedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public bool IsQuarantined { get; set; }
}

public sealed class SecurityAuditRecord
{
    public long Id { get; set; }
    public Guid? ActorId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid? FileId { get; set; }
    public string? CorrelationId { get; set; }
    public string? Details { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
}