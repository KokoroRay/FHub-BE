namespace Content.Application.Interfaces;

public interface IFileStorageService
{
    Task<(string StorageKey, long FileSizeBytes)> SaveFileAsync(Stream stream, string originalFileName, CancellationToken ct);
    Task<Stream> OpenReadStreamAsync(string storageKey, CancellationToken ct);
    Task<bool> ExistsAsync(string storageKey, CancellationToken ct);
    Task DeleteFileAsync(string storageKey, CancellationToken ct);
}

