using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

// Giao diện kho lưu trữ cho tài liệu học tập (StudyMaterial).
public interface IStudyMaterialRepository
{
    void Add(StudyMaterial material);
    Task<StudyMaterial?> FindAsync(long id, CancellationToken ct);
    Task<StudyMaterialPage> ListAsync(GetStudyMaterialsListQuery query, CancellationToken ct);
    Task SaveAsync(StudyMaterial material, CancellationToken ct);
    Task IncrementDownloadCountAsync(long id, CancellationToken ct);
}

