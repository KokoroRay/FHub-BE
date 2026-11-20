using Content.Application.DTOs.StudyMaterials;
using MediatR;

namespace Content.Application.Features.Queries.StudyMaterials;

public sealed record GetStudyMaterialsListQuery(
    long UserId,
    long? CourseId = null,
    string? MaterialType = null,
    string? Search = null,
    long? SemanticTagId = null,
    bool Mine = false,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null) : IRequest<StudyMaterialPage>;

public sealed record GetStudyMaterialDetailQuery(
    long UserId,
    long StudyMaterialId) : IRequest<StudyMaterialDto>;

public sealed record DownloadStudyMaterialQuery(
    long UserId,
    long StudyMaterialId,
    long? FileId = null) : IRequest<StudyMaterialDownloadResult>;

