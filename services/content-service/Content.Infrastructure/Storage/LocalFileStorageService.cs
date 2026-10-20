using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Content.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly string _publicBaseUrl;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configPath = configuration["FileStorage:BasePath"];
        _basePath = !string.IsNullOrWhiteSpace(configPath)
            ? Path.GetFullPath(configPath)
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "storage", "materials"));

        _publicBaseUrl = configuration["FileStorage:PublicUrl"]
            ?? configuration["R2:PublicUrl"]
            ?? "http://localhost:5004/storage";

        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    public async Task<(string StorageKey, long FileSizeBytes)> SaveFileAsync(Stream stream, string originalFileName, CancellationToken ct)
    {
        var result = await UploadAsync(stream, originalFileName, "materials", null, null, ct);
        return (result.StorageKey, result.FileSizeBytes);
    }

    public async Task<StorageUploadResult> UploadAsync(
        Stream stream,
        string originalFileName,
        string resourceType,
        string? scopeId = null,
        string? contentType = null,
        CancellationToken ct = default)
    {
        var storageKey = StoragePathResolver.GenerateStorageKey(resourceType, originalFileName, scopeId);
        var mime = StoragePathResolver.ResolveContentType(originalFileName, contentType);
        var fullPath = ResolveFullPath(storageKey);

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
        await stream.CopyToAsync(fileStream, ct);
        var size = fileStream.Length;

        var publicUrl = GetPublicUrl(storageKey);
        var fileName = Path.GetFileName(storageKey);

        return new StorageUploadResult(storageKey, publicUrl, size, mime, fileName);
    }

    public Task<Stream> OpenReadStreamAsync(string storageKey, CancellationToken ct)
    {
        var fullPath = ResolveFullPath(storageKey);
        if (!File.Exists(fullPath))
        {
            throw new StudyMaterialException("NOT_FOUND", "The requested physical file was not found on the server.");
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
        return Task.FromResult(stream);
    }

    public Task<bool> ExistsAsync(string storageKey, CancellationToken ct)
    {
        var fullPath = ResolveFullPath(storageKey);
        return Task.FromResult(File.Exists(fullPath));
    }

    public Task DeleteFileAsync(string storageKey, CancellationToken ct)
    {
        var fullPath = ResolveFullPath(storageKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
        return Task.CompletedTask;
    }

    public string GetPublicUrl(string storageKey)
    {
        var trimmedBase = _publicBaseUrl.TrimEnd('/');
        var trimmedKey = storageKey.TrimStart('/');
        return $"{trimmedBase}/{trimmedKey}";
    }

    private string ResolveFullPath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new StudyMaterialException("BAD_REQUEST", "Storage key cannot be empty.");

        // Storage keys must be relative paths and must not contain drive letters, absolute slashes, or path traversal
        if (storageKey.Contains(':') || storageKey.StartsWith('/') || storageKey.StartsWith('\\'))
        {
            throw new StudyMaterialException("FORBIDDEN", "Invalid storage key path traversal attempt.");
        }

        var normalizedKey = storageKey.Replace('\\', '/');
        var segments = normalizedKey.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(s => s == ".." || s == "."))
        {
            throw new StudyMaterialException("FORBIDDEN", "Invalid storage key path traversal attempt.");
        }

        var combined = Path.Combine(_basePath, Path.Combine(segments));
        var fullPath = Path.GetFullPath(combined);

        var basePathWithSep = _basePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullPathWithSep = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!fullPathWithSep.StartsWith(basePathWithSep, StringComparison.OrdinalIgnoreCase))
        {
            throw new StudyMaterialException("FORBIDDEN", "Invalid storage key path traversal attempt.");
        }

        return fullPath;
    }
}
