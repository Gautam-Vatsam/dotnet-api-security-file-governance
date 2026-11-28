using System.IO.Compression;

namespace Security.Api.Security;

public sealed record ValidatedFile(string Extension, string ContentType, string SafeFileName);

public sealed class FileSignatureValidator
{
    private const long MaximumFileSize = 20 * 1024 * 1024;

    public async Task<ValidatedFile> ValidateAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length <= 0 || file.Length > MaximumFileSize)
            throw new InvalidDataException("File size must be between 1 byte and 20 MB.");

        var safeName = SanitizeFileName(file.FileName);
        var extension = Path.GetExtension(safeName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => throw new InvalidDataException("Allowed formats are PDF, PNG, JPEG and DOCX.")
        };

        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            !string.Equals(file.ContentType, contentType, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(file.ContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The declared content type does not match the allowed file extension.");

        await using var stream = file.OpenReadStream();
        var header = new byte[8];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);

        var valid = extension switch
        {
            ".pdf" => read >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            ".png" => read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".docx" => read >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
            _ => false
        };

        if (!valid)
            throw new InvalidDataException("The file signature does not match the declared file type.");

        if (extension == ".docx")
        {
            stream.Position = 0;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count > 5000 ||
                !archive.Entries.Any(x => x.FullName.Equals("[Content_Types].xml", StringComparison.Ordinal)) ||
                !archive.Entries.Any(x => x.FullName.Equals("word/document.xml", StringComparison.Ordinal)))
                throw new InvalidDataException("The DOCX package structure is invalid or exceeds the entry limit.");
            if (archive.Entries.Sum(x => x.Length) > 100 * 1024 * 1024)
                throw new InvalidDataException("The uncompressed DOCX content exceeds the allowed limit.");
        }

        return new ValidatedFile(extension, contentType, safeName);
    }

    private static string SanitizeFileName(string original)
    {
        var name = Path.GetFileName(original).Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("A valid file name is required.");
        var safe = new string(name.Where(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_' or ' ').ToArray());
        safe = safe.Trim('.', ' ');
        if (safe.Length is 0 or > 150) throw new InvalidDataException("File name is invalid or too long.");
        return safe;
    }
}