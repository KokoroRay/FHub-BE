using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Content.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configPath = configuration["FileStorage:BasePath"];
        _basePath = !string.IsNullOrWhiteSpace(configPath)
            ? Path.GetFullPath(configPath)
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "storage", "materials"));

        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    public async Task<(string StorageKey, long FileSizeBytes)> SaveFileAsync(Stream stream, string originalFileName, CancellationToken ct)
    {
        var sanitizedFileName = Path.GetFileName(originalFileName);
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            sanitizedFileName = sanitizedFileName.Replace(c, '_');
        }

        var datePrefix = DateTime.UtcNow.ToString("yyyyMM");
        var storageKey = Path.Combine(datePrefix, $"{Guid.NewGuid():N}_{sanitizedFileName}").Replace('\\', '/');
        var fullPath = ResolveFullPath(storageKey);

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
        await stream.CopyToAsync(fileStream, ct);
        var size = fileStream.Length;

        return (storageKey, size);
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

