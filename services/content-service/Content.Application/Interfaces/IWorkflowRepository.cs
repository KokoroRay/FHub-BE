using Content.Application.DTOs.Workflows;
using Content.Application.Features.Queries.Workflows;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

// Giao diện kho lưu trữ cho bài viết quy trình (Workflow).
public interface IWorkflowRepository
{
    // Thêm mới một quy trình (kèm các bước) vào change tracker.
    void Add(Workflow workflow);

    // Tìm quy trình chưa bị xóa mềm theo ID (nạp sẵn các bước và thẻ ngữ nghĩa).
    Task<Workflow?> FindAsync(long id, CancellationToken ct);

    // Lưu thay đổi của quy trình (tạo mới hoặc cập nhật).
    Task SaveAsync(Workflow workflow, CancellationToken ct);

    // Lấy danh sách quy trình có phân trang và lọc theo điều kiện.
    Task<WorkflowPage> ListAsync(GetWorkflowsListQuery query, CancellationToken ct);
}
