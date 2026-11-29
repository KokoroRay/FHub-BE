using Content.Application.DTOs.StudyMaterials;
using MediatR;

namespace Content.Application.Features.Queries.StudyMaterials;

// Truy vấn danh sách tài liệu học tập có phân trang và bộ lọc.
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

// Truy vấn chi tiết một tài liệu học tập theo ID.
public sealed record GetStudyMaterialDetailQuery(
    long UserId,
    long StudyMaterialId) : IRequest<StudyMaterialDto>;

// Truy vấn tải xuống tệp đính kèm của tài liệu học tập.
public sealed record DownloadStudyMaterialQuery(
    long UserId,
    long StudyMaterialId,
    long? FileId = null) : IRequest<StudyMaterialDownloadResult>;

