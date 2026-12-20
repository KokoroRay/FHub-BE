using Content.Application.DTOs.StudyMaterials;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.StudyMaterials;

// Xử lý các truy vấn đọc và tải xuống tài liệu học tập (Study Material).
public sealed class StudyMaterialQueryHandlers(
    IStudyMaterialRepository repository,
    IFileStorageService storageService) :
    IRequestHandler<GetStudyMaterialsListQuery, StudyMaterialPage>,
    IRequestHandler<GetStudyMaterialDetailQuery, StudyMaterialDto>,
    IRequestHandler<DownloadStudyMaterialQuery, StudyMaterialDownloadResult>
{
    // Lấy danh sách tài liệu học tập có phân trang và bộ lọc
    public Task<StudyMaterialPage> Handle(GetStudyMaterialsListQuery request, CancellationToken ct)
        => repository.ListAsync(request, ct);

    // Lấy chi tiết tài liệu học tập (chỉ người tải lên mới xem được bản chưa xuất bản)
    public async Task<StudyMaterialDto> Handle(GetStudyMaterialDetailQuery request, CancellationToken ct)
    {
        var material = await repository.FindAsync(request.StudyMaterialId, ct);
        if (material is null || material.DeletedAt.HasValue)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.Status != "PUBLISHED" && material.UploaderUserId != request.UserId)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        return Map(material);
    }

    // Xử lý tải tệp tài liệu học tập từ kho lưu trữ và tăng lượt tải
    public async Task<StudyMaterialDownloadResult> Handle(DownloadStudyMaterialQuery request, CancellationToken ct)
    {
        var material = await repository.FindAsync(request.StudyMaterialId, ct);
        if (material is null || material.DeletedAt.HasValue)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.Status != "PUBLISHED" && material.UploaderUserId != request.UserId)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        // Chỉ hỗ trợ tải trực tiếp với tài liệu dạng FILE
        if (material.MaterialType != "FILE")
            throw new StudyMaterialException("BAD_REQUEST", "External link materials cannot be downloaded directly. Please access the external URL.");

        string? storageKey;
        string? mimeType;
        string? fileName;

        // Chọn tệp cụ thể theo FileId hoặc lấy tệp chính đầu tiên nếu không chỉ định
        if (request.FileId.HasValue)
        {
            var targetFile = material.Files.FirstOrDefault(f => f.StudyMaterialFileId == request.FileId.Value);
            if (targetFile is null)
                throw new StudyMaterialException("NOT_FOUND", "Requested file not found in this study material.");

            storageKey = targetFile.StorageObjectKey;
            mimeType = targetFile.MimeType;
            fileName = targetFile.FileName;
        }
        else
        {
            var primaryFile = material.Files
                .OrderBy(f => f.DisplayOrder)
                .ThenBy(f => f.StudyMaterialFileId)
                .FirstOrDefault();

            storageKey = primaryFile?.StorageObjectKey ?? material.StorageObjectKey;
            mimeType = primaryFile?.MimeType ?? material.MimeType;
            fileName = primaryFile?.FileName ?? material.FileName;
        }

        // Kiểm tra tồn tại tệp vật lý, mở luồng đọc và tăng lượt tải
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new StudyMaterialException("NOT_FOUND", "Storage key not found for this material.");

        if (!await storageService.ExistsAsync(storageKey, ct))
            throw new StudyMaterialException("NOT_FOUND", "Physical file not found on storage server.");

        var stream = await storageService.OpenReadStreamAsync(storageKey, ct);
        await repository.IncrementDownloadCountAsync(material.StudyMaterialId, ct);

        return new StudyMaterialDownloadResult(
            stream,
            mimeType ?? "application/octet-stream",
            fileName ?? "download.bin");
    }

    // Chuyển đổi danh sách tệp đính kèm (hỗ trợ tương thích ngược với tài liệu 1 tệp cũ)
    private static IReadOnlyList<StudyMaterialFileDto> MapFiles(StudyMaterial m)
    {
        if (m.Files.Count > 0)
        {
            return m.Files
                .OrderBy(f => f.DisplayOrder)
                .ThenBy(f => f.StudyMaterialFileId)
                .Select(f => new StudyMaterialFileDto(
                    f.StudyMaterialFileId,
                    f.FileName,
                    f.FileSizeBytes,
                    f.MimeType,
                    f.DisplayOrder))
                .ToArray();
        }

        if (m.MaterialType == "FILE" && !string.IsNullOrWhiteSpace(m.FileName))
        {
            return [new StudyMaterialFileDto(0, m.FileName, m.FileSizeBytes ?? 0, m.MimeType, 0)];
        }

        return [];
    }

    // Chuyển đổi entity StudyMaterial sang DTO
    private static StudyMaterialDto Map(StudyMaterial m) => new(
        m.StudyMaterialId,
        m.UploaderUserId,
        m.CourseId,
        m.Title,
        m.Description,
        m.MaterialType,
        m.FileName,
        m.FileSizeBytes,
        m.MimeType,
        m.ExternalUrl,
        m.IsPinned,
        m.Status,
        m.DownloadCount,
        m.CreatedAt,
        m.UpdatedAt,
        m.ContentTags.Select(t => t.SemanticTagId).Order().ToArray(),
        MapFiles(m));
}
