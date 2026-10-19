namespace Content.Application.Interfaces;

public sealed record StorageUploadResult(
    string StorageKey,
    string PublicUrl,
    long FileSizeBytes,
    string MimeType,
    string FileName);

public interface IFileStorageService
{
    // Legacy support for study materials
    Task<(string StorageKey, long FileSizeBytes)> SaveFileAsync(Stream stream, string originalFileName, CancellationToken ct);
    
    // Enterprise structured upload for all resource types (materials, avatars, question images, answer images, article covers)
    Task<StorageUploadResult> UploadAsync(
        Stream stream,
        string originalFileName,
        string resourceType,
        string? scopeId = null,
        string? contentType = null,
        CancellationToken ct = default);

    Task<Stream> OpenReadStreamAsync(string storageKey, CancellationToken ct);
    Task<bool> ExistsAsync(string storageKey, CancellationToken ct);
    Task DeleteFileAsync(string storageKey, CancellationToken ct);
    string GetPublicUrl(string storageKey);
}
