using Content.Application.DTOs.StudyMaterials;
using Content.Application.Interfaces;
using Content.Application.Validators.StudyMaterials;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.StudyMaterials;

public sealed class StudyMaterialCommandHandlers(
    IStudyMaterialRepository repository,
    IFileStorageService storageService,
    TimeProvider clock) :
    IRequestHandler<UploadStudyMaterialFileCommand, StudyMaterialDto>,
    IRequestHandler<AddStudyMaterialLinkCommand, StudyMaterialDto>,
    IRequestHandler<UpdateStudyMaterialMetadataCommand, StudyMaterialDto>,
    IRequestHandler<DeleteStudyMaterialCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    public async Task<StudyMaterialDto> Handle(UploadStudyMaterialFileCommand request, CancellationToken ct)
    {
        // 1. Validate file magic bytes to prevent extension spoofing
        var headerBytes = new byte[8];
        var bytesRead = await request.FileStream.ReadAsync(headerBytes, ct);
        request.FileStream.Position = 0; // Reset position for saving

        var actualHeader = headerBytes.Take(bytesRead).ToArray();
        if (!StudyMaterialTextRules.ValidateFileMagicBytes(actualHeader, request.FileName))
        {
            throw new StudyMaterialException("INVALID_FILE_CONTENT",
                "Uploaded file content does not match its file extension or contains invalid binary data.");
        }

        // 2. Save physical file to storage
        var (storageKey, fileSizeBytes) = await storageService.SaveFileAsync(request.FileStream, request.FileName, ct);

        // 3. Create StudyMaterial entity
        var material = new StudyMaterial
        {
            UploaderUserId = request.UserId,
            CourseNodeId = request.Request.CourseNodeId,
            Title = StudyMaterialTextRules.NormalizeSingleLine(request.Request.Title),
            Description = string.IsNullOrWhiteSpace(request.Request.Description) ? null : request.Request.Description.Trim(),
            MaterialType = "FILE",
            FileName = Path.GetFileName(request.FileName),
            StorageObjectKey = storageKey,
            ExternalUrl = null,
            MimeType = string.IsNullOrWhiteSpace(request.ContentType) ? "application/octet-stream" : request.ContentType,
            FileSizeBytes = fileSizeBytes,
            IsPinned = false,
            Status = "PUBLISHED",
            DownloadCount = 0,
            CreatedAt = Now,
            UpdatedAt = Now
        };

        ApplyTags(material, request.Request.SemanticTagIds, request.UserId);
        repository.Add(material);
        await repository.SaveAsync(material, ct);

        return Map(material);
    }

    public async Task<StudyMaterialDto> Handle(AddStudyMaterialLinkCommand request, CancellationToken ct)
    {
        var material = new StudyMaterial
        {
            UploaderUserId = request.UserId,
            CourseNodeId = request.Request.CourseNodeId,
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

        return Map(material);
    }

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
        material.UpdatedAt = Now;

        if (request.Request.SemanticTagIds != null)
        {
            ApplyTags(material, request.Request.SemanticTagIds, request.UserId);
        }

        await repository.SaveAsync(material, ct);
        return Map(material);
    }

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

    private static StudyMaterialDto Map(StudyMaterial m) => new(
        m.StudyMaterialId,
        m.UploaderUserId,
        m.CourseNodeId,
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
        m.ContentTags.Select(t => t.SemanticTagId).Order().ToArray());
}

