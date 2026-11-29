using Content.Application.DTOs.Workflows;
using MediatR;

namespace Content.Application.Features.Queries.Workflows;

// Truy vấn danh sách quy trình có phân trang (Mine=true lấy toàn bộ bài của mình, Mine=false chỉ lấy PUBLISHED).
public sealed record GetWorkflowsListQuery(
    long UserId,
    long? CourseId = null,
    string? Search = null,
    bool Mine = false,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null) : IRequest<WorkflowPage>;

// Truy vấn chi tiết đầy đủ của một quy trình theo ID.
public sealed record GetWorkflowDetailQuery(
    long UserId,
    long WorkflowId) : IRequest<WorkflowDetailDto>;
