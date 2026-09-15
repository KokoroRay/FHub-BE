using System;

namespace Academic.Taxonomy.Domain.Entities;

public class MajorCourse
{
    public int MajorCourseId { get; set; }
    public int MajorId { get; set; }
    public int CourseNodeId { get; set; }
    public bool IsCompulsory { get; set; } = true;
    public int? SemesterTerm { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual Major? Major { get; set; }
    public virtual CourseNode? CourseNode { get; set; }
}
