using Content.Application.DTOs.Moderation;
using Content.Application.DTOs.StudyMaterials;
using Content.Application.Interfaces;
using Content.Application.Validators.StudyMaterials;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.StudyMaterials;

// Xử lý các lệnh tải tệp, thêm liên kết, cập nhật siêu dữ liệu và xóa mềm tài liệu học tập.
public sealed class StudyMaterialCommandHandlers(
    IStudyMaterialRepository repository,
    IFileStorageService storageService,
    TimeProvider clock,
    IContentModerationService? moderationService = null) :
    IRequestHandler<UploadStudyMaterialFileCommand, StudyMaterialDto>,
    IRequestHandler<UploadStudyMaterialFilesCommand, StudyMaterialDto>,
    IRequestHandler<AddStudyMaterialLinkCommand, StudyMaterialDto>,
    IRequestHandler<UpdateStudyMaterialMetadataCommand, StudyMaterialDto>,
    IRequestHandler<DeleteStudyMaterialCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Chuyển tiếp lệnh tải lên 1 tệp sang luồng xử lý chung cho nhiều tệp.
    public async Task<StudyMaterialDto> Handle(UploadStudyMaterialFileCommand request, CancellationToken ct)
    {
        var singleFileCommand = new UploadStudyMaterialFilesCommand(
            request.UserId,
            request.Request,
            [new UploadMaterialFileItem(request.FileStream, request.FileName, request.ContentType, request.FileSizeBytes)]);

        return await Handle(singleFileCommand, ct);
    }

    // Tải lên nhiều tệp tài liệu học tập: kiểm tra magic bytes, lưu tệp vật lý và tạo bản ghi cơ sở dữ liệu.
    public async Task<StudyMaterialDto> Handle(UploadStudyMaterialFilesCommand request, CancellationToken ct)
    {
        if (request.Files is null || request.Files.Count == 0)
        {
            throw new StudyMaterialException("VALIDATION_ERROR", "At least one non-empty file must be uploaded.");
        }

        // Bước 1: Kiểm tra magic bytes cho toàn bộ tệp trước khi lưu bất kỳ tệp nào lên bộ lưu trữ
        foreach (var file in request.Files)
        {
            var headerBytes = new byte[8];
            var bytesRead = await file.FileStream.ReadAsync(headerBytes, ct);
            if (file.FileStream.CanSeek)
            {
                file.FileStream.Position = 0;
            }

            var actualHeader = headerBytes.Take(bytesRead).ToArray();
            if (!StudyMaterialTextRules.ValidateFileMagicBytes(actualHeader, file.FileName))
            {
                throw new StudyMaterialException("INVALID_FILE_CONTENT",
                    $"Uploaded file '{Path.GetFileName(file.FileName)}' content does not match its file extension or contains invalid binary data.");
            }
        }

        // Bước 2: Lưu toàn bộ tệp vật lý lên dịch vụ lưu trữ
        var savedFiles = new List<(string FileName, string StorageKey, string MimeType, long FileSizeBytes, int DisplayOrder)>();
        var order = 0;
        foreach (var file in request.Files)
        {
            var (storageKey, fileSizeBytes) = await storageService.SaveFileAsync(file.FileStream, file.FileName, ct);
            var cleanFileName = Path.GetFileName(file.FileName);
            var mimeType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
            savedFiles.Add((cleanFileName, storageKey, mimeType, fileSizeBytes, order++));
        }

        var primary = savedFiles[0];
        var totalBytes = savedFiles.Sum(f => f.FileSizeBytes);

        // Bước 3: Khởi tạo thực thể StudyMaterial cùng các tệp con và đồng bộ thẻ ngữ nghĩa
        var material = new StudyMaterial
        {
            UploaderUserId = request.UserId,
            CourseId = request.Request.CourseId,
            Title = StudyMaterialTextRules.NormalizeSingleLine(request.Request.Title),
            Description = string.IsNullOrWhiteSpace(request.Request.Description) ? null : request.Request.Description.Trim(),
            MaterialType = "FILE",
            FileName = primary.FileName,
            StorageObjectKey = primary.StorageKey,
            ExternalUrl = null,
            MimeType = primary.MimeType,
            FileSizeBytes = totalBytes,
            IsPinned = false,
            Status = "PUBLISHED",
            DownloadCount = 0,
            CreatedAt = Now,
            UpdatedAt = Now
        };

        foreach (var saved in savedFiles)
        {
            material.Files.Add(new StudyMaterialFile
            {
                FileName = saved.FileName,
                StorageObjectKey = saved.StorageKey,
                MimeType = saved.MimeType,
                FileSizeBytes = saved.FileSizeBytes,
                DisplayOrder = saved.DisplayOrder,
                CreatedAt = Now
            });
        }

        ApplyTags(material, request.Request.SemanticTagIds, request.UserId);
        repository.Add(material);
        await repository.SaveAsync(material, ct);

        if (moderationService != null && !string.IsNullOrWhiteSpace(material.ExternalUrl))
        {
            var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
                TargetType: "STUDY_MATERIAL",
                TargetId: material.StudyMaterialId,
                AuthorUserId: request.UserId,
                Title: material.Title,
                Content: $"{material.Description ?? ""} {material.ExternalUrl}".Trim()
            ), ct);

            if (scan.Action == "AUTO_REJECT")
            {
                material.Status = "REJECTED";
                material.DeletedAt = Now;
                await repository.SaveAsync(material, ct);
                throw new StudyMaterialException("CONTENT_MODERATION_REJECTED", $"{scan.ViolationReason}. Vui lòng kiểm tra lại đường dẫn.");
            }
        }

        return Map(material);
    }

    // Thêm tài liệu học tập dạng liên kết ngoài (LINK) và gắn thẻ ngữ nghĩa.
    public async Task<StudyMaterialDto> Handle(AddStudyMaterialLinkCommand request, CancellationToken ct)
    {
        var material = new StudyMaterial
        {
            UploaderUserId = request.UserId,
            CourseId = request.Request.CourseId,
            Title = StudyMaterialTextRules.NormalizeSingleLine(request.Request.Title),
            Description = string.IsNullOrWhiteSpace(request.Request.Description) ? null : request.Request.Description.Trim(),
            MaterialType = "LINK",
            FileName = null,
            StorageObjectKey = null,
            ExternalUrl = request.Request.ExternalUrl.Trim(),
            MimeType = null,
            FileSizeBytes = null,
            IsPinned = false,
            Status = "PUBLISHED",
            DownloadCount = 0,
            CreatedAt = Now,
            UpdatedAt = Now
        };

        ApplyTags(material, request.Request.SemanticTagIds, request.UserId);
        repository.Add(material);
        await repository.SaveAsync(material, ct);

        if (moderationService != null && !string.IsNullOrWhiteSpace(material.ExternalUrl))
        {
            var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
                TargetType: "STUDY_MATERIAL",
                TargetId: material.StudyMaterialId,
                AuthorUserId: request.UserId,
                Title: material.Title,
                Content: $"{material.Description ?? ""} {material.ExternalUrl}".Trim()
            ), ct);

            if (scan.Action == "AUTO_REJECT")
            {
                material.Status = "REJECTED";
                material.DeletedAt = Now;
                await repository.SaveAsync(material, ct);
                throw new StudyMaterialException("CONTENT_MODERATION_REJECTED", $"{scan.ViolationReason}. Vui lòng kiểm tra lại đường dẫn.");
            }
        }

        return Map(material);
    }

    // Cập nhật siêu dữ liệu (tiêu đề, mô tả, môn học, liên kết, thẻ) của tài liệu học tập.
    public async Task<StudyMaterialDto> Handle(UpdateStudyMaterialMetadataCommand request, CancellationToken ct)
    {
        var material = await repository.FindAsync(request.StudyMaterialId, ct);
        if (material is null || material.DeletedAt.HasValue)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.UploaderUserId != request.UserId)
            throw new StudyMaterialException("FORBIDDEN", "Only the uploader can modify this study material.");

        if (material.MaterialType == "FILE" && !string.IsNullOrWhiteSpace(request.Request.ExternalUrl))
            throw new StudyMaterialException("BAD_REQUEST", "Cannot set an external URL for a file-based study material.");

        if (material.MaterialType == "LINK" && !string.IsNullOrWhiteSpace(request.Request.ExternalUrl))
        {
            material.ExternalUrl = request.Request.ExternalUrl.Trim();
        }

        material.Title = StudyMaterialTextRules.NormalizeSingleLine(request.Request.Title);
        material.Description = string.IsNullOrWhiteSpace(request.Request.Description) ? null : request.Request.Description.Trim();
        if (request.Request.UpdateCourseId)
        {
            material.CourseId = request.Request.CourseId;
        }
        material.UpdatedAt = Now;

        if (request.Request.SemanticTagIds != null)
        {
            ApplyTags(material, request.Request.SemanticTagIds, request.UserId);
        }

        await repository.SaveAsync(material, ct);
        return Map(material);
    }

    // Xóa mềm tài liệu học tập (chỉ người tải lên mới có quyền xóa).
    public async Task Handle(DeleteStudyMaterialCommand request, CancellationToken ct)
    {
        var material = await repository.FindAsync(request.StudyMaterialId, ct);
        if (material is null || material.DeletedAt.HasValue)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.UploaderUserId != request.UserId)
            throw new StudyMaterialException("FORBIDDEN", "Only the uploader can delete this study material.");

        material.DeletedAt = Now;
        material.UpdatedAt = Now;

        await repository.SaveAsync(material, ct);
    }

    // Đồng bộ danh sách thẻ ngữ nghĩa gắn với tài liệu học tập.
    private void ApplyTags(StudyMaterial material, long[]? tagIds, long userId)
    {
        var ids = tagIds ?? [];
        foreach (var tag in material.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
            material.ContentTags.Remove(tag);

        foreach (var id in ids.Where(id => material.ContentTags.All(t => t.SemanticTagId != id)))
            material.ContentTags.Add(new ContentTag
            {
                SemanticTagId = id,
                AssignedByUserId = userId,
                AssignedAt = Now
            });
    }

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
