namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ phát sinh khi tạo môn học với mã môn (CourseCode) đã tồn tại (HTTP 409 Conflict)
public sealed class CourseCodeAlreadyExistsException : ConflictException
{
    public string CourseCode { get; }

    public CourseCodeAlreadyExistsException(string courseCode)
        : base($"A CourseNode with CourseCode '{courseCode}' already exists.")
    {
        CourseCode = courseCode;
    }
}
