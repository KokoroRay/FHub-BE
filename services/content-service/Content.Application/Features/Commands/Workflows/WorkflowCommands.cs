using Content.Application.DTOs.Workflows;
using MediatR;

namespace Content.Application.Features.Commands.Workflows;

// Lệnh tạo mới bài viết quy trình kèm danh sách các bước ban đầu.
public sealed record CreateWorkflowCommand(
    long AuthorUserId,
    CreateWorkflowRequest Request) : IRequest<WorkflowDetailDto>;

// Lệnh cập nhật bài viết quy trình (chỉ tác giả gốc được phép sửa; thay thế toàn bộ danh sách bước).
public sealed record UpdateWorkflowCommand(
    long RequestingUserId,
    long WorkflowId,
    UpdateWorkflowRequest Request) : IRequest<WorkflowDetailDto>;

// Lệnh xóa mềm bài viết quy trình (chỉ tác giả gốc được phép xóa).
public sealed record DeleteWorkflowCommand(
    long RequestingUserId,
    long WorkflowId) : IRequest;
