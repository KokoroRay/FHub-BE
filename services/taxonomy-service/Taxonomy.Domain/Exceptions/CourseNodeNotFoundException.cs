namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ phát sinh khi không tìm thấy môn học theo mã định danh yêu cầu (HTTP 404 Not Found)
public sealed class CourseNodeNotFoundException : NotFoundException
{
    public long CourseNodeId { get; }

    public CourseNodeNotFoundException(long courseNodeId)
        : base($"CourseNode with Id '{courseNodeId}' was not found.")
    {
        CourseNodeId = courseNodeId;
    }

    public CourseNodeNotFoundException(string message)
        : base(message)
    {
    }
}
