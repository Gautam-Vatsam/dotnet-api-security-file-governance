namespace Security.Api.Storage;

public interface IPrivateFileStore
{
    Task SaveAsync(string storageKey, Stream content, CancellationToken ct);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken ct);
    Task DeleteAsync(string storageKey, CancellationToken ct);
}

public sealed class FileSystemPrivateFileStore(IWebHostEnvironment environment, IConfiguration configuration)
    : IPrivateFileStore
{
    private string RootPath
    {
        get
        {
            var configured = configuration["Storage:RootPath"] ?? "App_Data/private-files";
            var root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));
            Directory.CreateDirectory(root);
            return root;
        }
    }

    private string ResolvePath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || storageKey.Contains('/') || storageKey.Contains('\\') ||
            storageKey.Contains("..", StringComparison.Ordinal))
            throw new InvalidDataException("Invalid storage key.");

        var path = Path.GetFullPath(Path.Combine(RootPath, storageKey));
        if (!path.StartsWith(RootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidDataException("Storage path traversal was rejected.");
        return path;
    }

    public async Task SaveAsync(string storageKey, Stream content, CancellationToken ct)
    {
        var path = ResolvePath(storageKey);
        await using var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(destination, ct);
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Stream stream = new FileStream(ResolvePath(storageKey), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var path = ResolvePath(storageKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }
}