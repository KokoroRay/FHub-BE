namespace Content.Application.Interfaces;

// Kết quả trả về sau khi tải tệp tin lên hệ thống lưu trữ.
public sealed record StorageUploadResult(
    string StorageKey,
    string PublicUrl,
    long FileSizeBytes,
    string MimeType,
    string FileName);

// Giao diện dịch vụ lưu trữ và truy xuất tệp tin (tài liệu học tập, ảnh bìa, ảnh đính kèm).
public interface IFileStorageService
{
    // Hỗ trợ lưu tệp kiểu cũ cho tài liệu học tập
    Task<(string StorageKey, long FileSizeBytes)> SaveFileAsync(Stream stream, string originalFileName, CancellationToken ct);
    
    // Tải tệp có cấu trúc thư mục cho mọi loại tài nguyên (materials, avatars, ảnh câu hỏi/câu trả lời, ảnh bìa)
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
