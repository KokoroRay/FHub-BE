using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

public interface IStudyMaterialRepository
{
    void Add(StudyMaterial material);
    Task<StudyMaterial?> FindAsync(long id, CancellationToken ct);
    Task<StudyMaterialPage> ListAsync(GetStudyMaterialsListQuery query, CancellationToken ct);
    Task SaveAsync(StudyMaterial material, CancellationToken ct);
    Task IncrementDownloadCountAsync(long id, CancellationToken ct);
}

