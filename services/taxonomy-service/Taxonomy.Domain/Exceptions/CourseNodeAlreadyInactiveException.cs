namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ phát sinh khi cố gắng vô hiệu hóa một môn học đã ở trạng thái ngừng hoạt động (HTTP 409 Conflict)
public sealed class CourseNodeAlreadyInactiveException : ConflictException
{
    public long CourseNodeId { get; }

    public CourseNodeAlreadyInactiveException(long courseNodeId)
        : base($"CourseNode with Id '{courseNodeId}' is already inactive (soft-deleted).")
    {
        CourseNodeId = courseNodeId;
    }
}
