using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Workflows;

// Xử lý các truy vấn đọc dữ liệu cho Workflow: danh sách và chi tiết.
public sealed class WorkflowQueryHandlers(
    IWorkflowRepository repository) :
    IRequestHandler<GetWorkflowsListQuery, WorkflowPage>,
    IRequestHandler<GetWorkflowDetailQuery, WorkflowDetailDto>
{
    // Lấy danh sách workflow có phân trang và bộ lọc
    public Task<WorkflowPage> Handle(GetWorkflowsListQuery request, CancellationToken ct)
        => repository.ListAsync(request, ct);

    // Lấy chi tiết một workflow (chỉ tác giả mới xem được bản chưa xuất bản)
    public async Task<WorkflowDetailDto> Handle(GetWorkflowDetailQuery request, CancellationToken ct)
    {
        var workflow = await repository.FindAsync(request.WorkflowId, ct);

        if (workflow is null || workflow.DeletedAt.HasValue)
            throw new WorkflowException("NOT_FOUND", "Workflow not found.");

        // Người không phải tác giả chỉ được xem các workflow đã xuất bản
        if (workflow.Status != "PUBLISHED" && workflow.AuthorUserId != request.UserId)
            throw new WorkflowException("NOT_FOUND", "Workflow not found.");

        return WorkflowCommandHandlers.MapDetail(workflow);
    }
}
