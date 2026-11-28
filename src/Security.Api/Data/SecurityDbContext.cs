using Microsoft.EntityFrameworkCore;
using Security.Api.Models;

namespace Security.Api.Data;

public sealed class SecurityDbContext(DbContextOptions<SecurityDbContext> options) : DbContext(options)
{
    public DbSet<FileRecord> Files => Set<FileRecord>();
    public DbSet<SecurityAuditRecord> SecurityAudit => Set<SecurityAuditRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<FileRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StorageKey).IsUnique();
            e.HasIndex(x => new { x.OwnerId, x.UploadedAtUtc });
            e.Property(x => x.StorageKey).HasMaxLength(200).IsRequired();
            e.Property(x => x.OriginalFileName).HasMaxLength(180).IsRequired();
            e.Property(x => x.Extension).HasMaxLength(12).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
            e.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        });
        builder.Entity<SecurityAuditRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            e.Property(x => x.CorrelationId).HasMaxLength(80);
            e.Property(x => x.Details).HasMaxLength(1000);
        });
    }
}