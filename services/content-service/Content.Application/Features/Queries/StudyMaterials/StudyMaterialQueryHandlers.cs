using Content.Application.DTOs.StudyMaterials;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.StudyMaterials;

public sealed class StudyMaterialQueryHandlers(
    IStudyMaterialRepository repository,
    IFileStorageService storageService) :
    IRequestHandler<GetStudyMaterialsListQuery, StudyMaterialPage>,
    IRequestHandler<GetStudyMaterialDetailQuery, StudyMaterialDto>,
    IRequestHandler<DownloadStudyMaterialQuery, StudyMaterialDownloadResult>
{
    public Task<StudyMaterialPage> Handle(GetStudyMaterialsListQuery request, CancellationToken ct)
        => repository.ListAsync(request, ct);

    public async Task<StudyMaterialDto> Handle(GetStudyMaterialDetailQuery request, CancellationToken ct)
    {
        var material = await repository.FindAsync(request.StudyMaterialId, ct);
        if (material is null || material.DeletedAt.HasValue)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.Status != "PUBLISHED" && material.UploaderUserId != request.UserId)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        return Map(material);
    }

    public async Task<StudyMaterialDownloadResult> Handle(DownloadStudyMaterialQuery request, CancellationToken ct)
    {
        var material = await repository.FindAsync(request.StudyMaterialId, ct);
        if (material is null || material.DeletedAt.HasValue)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.Status != "PUBLISHED" && material.UploaderUserId != request.UserId)
            throw new StudyMaterialException("NOT_FOUND", "Study material not found.");

        if (material.MaterialType != "FILE")
            throw new StudyMaterialException("BAD_REQUEST", "External link materials cannot be downloaded directly. Please access the external URL.");

        if (string.IsNullOrWhiteSpace(material.StorageObjectKey))
            throw new StudyMaterialException("NOT_FOUND", "Storage key not found for this material.");

        if (!await storageService.ExistsAsync(material.StorageObjectKey, ct))
            throw new StudyMaterialException("NOT_FOUND", "Physical file not found on storage server.");

        var stream = await storageService.OpenReadStreamAsync(material.StorageObjectKey, ct);
        await repository.IncrementDownloadCountAsync(material.StudyMaterialId, ct);

        return new StudyMaterialDownloadResult(
            stream,
            material.MimeType ?? "application/octet-stream",
            material.FileName ?? "download.bin");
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

